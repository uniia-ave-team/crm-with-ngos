#!/usr/bin/env node
// Writes THIRD-PARTY-NOTICES.md: the third-party components of the API (apps/api), its Docker
// image, the local stack (compose.yaml), the deployment kit (deploy/), CI (.github/workflows) and
// the documentation site (docs/), with their licenses and a compatibility check against the project
// license, AGPL-3.0-or-later.
// The web client (apps/web) keeps its own list.
//
// Usage: just third-party   (or: node scripts/third-party-notices.mjs)
//
// Needs the .NET SDK, a running Docker engine and network access: the script publishes Crm.Api and
// Crm.Cli the way apps/api/Dockerfile does, starts the runtime base image to read its Alpine
// packages, and asks the GitHub API for the licenses of the actions (set GITHUB_TOKEN to lift the
// rate limit). Package metadata is the source of truth; scripts/third-party-notices.json holds what
// the metadata does not say and the license policy.

import { execFileSync } from 'node:child_process';
import { createHash } from 'node:crypto';
import { existsSync, mkdtempSync, readFileSync, readdirSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = join(dirname(fileURLToPath(import.meta.url)), '..');
const facts = JSON.parse(readFileSync(join(root, 'scripts', 'third-party-notices.json'), 'utf8'));
const outputFile = 'THIRD-PARTY-NOTICES.md';

const solution = 'apps/api/Crm.slnx';
// The projects apps/api/Dockerfile publishes into the image.
const imageProjects = ['Crm.Api', 'Crm.Cli'];
const apiDockerfile = 'apps/api/Dockerfile';
// The local stack and the deployment kit; the kit's own images (yavir-api, yavir-web) are skipped.
const composeFiles = ['compose.yaml', 'deploy/compose.yaml', 'deploy/compose.server.yaml'];
const docsLockFile = 'docs/package-lock.json';
const workflowsDir = '.github/workflows';
const toolsManifest = 'dotnet-tools.json';

const compatible = new Set(facts.policy.compatible.map((id) => id.toLowerCase()));
const free = new Set([...compatible, ...facts.policy.freeNotCompatible.map((id) => id.toLowerCase())]);
const separatePrograms = new Set(facts.os.separatePrograms.packages);

// --- Helpers -----------------------------------------------------------------

function log(message) {
  process.stderr.write(`${message}\n`);
}

function run(command, args) {
  return execFileSync(command, args, {
    cwd: root,
    encoding: 'utf8',
    maxBuffer: 256 * 1024 * 1024,
    stdio: ['ignore', 'pipe', 'inherit'],
  });
}

function read(path) {
  return readFileSync(join(root, path), 'utf8');
}

function compareText(a, b) {
  const x = a.toLowerCase();
  const y = b.toLowerCase();
  return x < y ? -1 : x > y ? 1 : 0;
}

function byName(a, b) {
  return compareText(a.name, b.name) || compareText(a.version ?? '', b.version ?? '');
}

// --- License expressions -----------------------------------------------------

// Parses an SPDX license expression into a tree of { or }, { and } and { id, exception } nodes.
function parseLicense(expression) {
  const tokens = expression.replace(/[()]/g, ' $& ').trim().split(/\s+/);
  let position = 0;
  const peek = () => tokens[position];
  const next = () => tokens[position++];

  function primary() {
    if (peek() === '(') {
      next();
      const node = or();
      if (next() !== ')') throw new Error(`Unbalanced license expression "${expression}"`);
      return node;
    }
    const id = next();
    if (!id || /^(AND|OR|WITH|\))$/i.test(id)) throw new Error(`Invalid license expression "${expression}"`);
    if (/^WITH$/i.test(peek() ?? '')) {
      next();
      return { id, exception: next() };
    }
    return { id };
  }
  function and() {
    const nodes = [primary()];
    while (/^AND$/i.test(peek() ?? '')) {
      next();
      nodes.push(primary());
    }
    return nodes.length === 1 ? nodes[0] : { and: nodes };
  }
  function or() {
    const nodes = [and()];
    while (/^OR$/i.test(peek() ?? '')) {
      next();
      nodes.push(and());
    }
    return nodes.length === 1 ? nodes[0] : { or: nodes };
  }

  const tree = or();
  if (position !== tokens.length) throw new Error(`Invalid license expression "${expression}"`);
  return tree;
}

// True when the expression can be satisfied with licenses from `allowed` (a set of lower-case ids).
function satisfies(node, allowed) {
  if (node.or) return node.or.some((child) => satisfies(child, allowed));
  if (node.and) return node.and.every((child) => satisfies(child, allowed));
  const id = node.id.toLowerCase().replace(/\+$/, '-or-later');
  return allowed.has(id) || (node.exception !== undefined && allowed.has(`${id} with ${node.exception.toLowerCase()}`));
}

function licenseIn(license, allowed) {
  if (!license) return false;
  try {
    return satisfies(parseLicense(license), allowed);
  } catch {
    return false;
  }
}

// Status of a component that is combined with the project code (the API image).
function combinedStatus(license) {
  if (licenseIn(license, compatible)) return 'ok';
  return license ? 'incompatible' : 'unknown';
}

// Status of a tool or a separate program that is not combined with the project code.
function separateStatus(license) {
  if (licenseIn(license, free)) return 'ok';
  return license ? 'not-free' : 'unknown';
}

// --- NuGet -------------------------------------------------------------------

function nugetGlobalPackages() {
  const line = run('dotnet', ['nuget', 'locals', 'global-packages', '--list']);
  const path = line.slice(line.indexOf(':') + 1).trim();
  if (!existsSync(path)) throw new Error(`NuGet global packages folder not found: ${path}`);
  return path;
}

function nuspecLicense(packagesDir, id, version) {
  const override = facts.nuget.packages[`${id}@${version}`];
  if (override) return { license: override.license, basis: `вручну: ${override.source}` };

  const dir = join(packagesDir, id.toLowerCase(), version.toLowerCase());
  const nuspecName = existsSync(dir) ? readdirSync(dir).find((name) => name.toLowerCase().endsWith('.nuspec')) : undefined;
  if (!nuspecName) return { license: null, problem: `не знайдено ${id}.nuspec у кеші NuGet` };
  const nuspec = readFileSync(join(dir, nuspecName), 'utf8');

  const license = nuspec.match(/<license\s[^>]*type="(expression|file)"[^>]*>([^<]+)<\/license>/);
  if (license?.[1] === 'expression') return { license: license[2].trim() };
  if (license?.[1] === 'file') {
    const file = license[2].trim();
    const text = readFileSync(join(dir, file), 'utf8').replace(/\r\n/g, '\n');
    const sha256 = createHash('sha256').update(text).digest('hex');
    const known = facts.nuget.licenseFiles[sha256];
    if (known) return { license: known.license, basis: `файл ${file} у пакеті` };
    return { license: null, problem: `файл ліцензії ${file} (sha256 ${sha256}) ще не перевірено` };
  }
  const url = nuspec.match(/<licenseUrl>([^<]+)<\/licenseUrl>/)?.[1].trim();
  if (url && facts.nuget.licenseUrls[url]) return { license: facts.nuget.licenseUrls[url], basis: 'licenseUrl' };
  return { license: null, problem: url ? `лише licenseUrl ${url}` : 'пакет не вказує ліцензію' };
}

function listPackages() {
  const listing = JSON.parse(run('dotnet', ['list', solution, 'package', '--include-transitive', '--format', 'json']));
  const packages = new Map();
  const projects = [];
  for (const project of listing.projects) {
    const name = project.path.replace(/\\/g, '/').split('/').pop().replace(/\.csproj$/, '');
    projects.push(name);
    for (const framework of project.frameworks ?? []) {
      const groups = [
        [true, framework.topLevelPackages ?? []],
        [false, framework.transitivePackages ?? []],
      ];
      for (const [direct, list] of groups) {
        for (const reference of list) {
          const key = `${reference.id}@${reference.resolvedVersion}`.toLowerCase();
          const entry = packages.get(key) ?? {
            name: reference.id,
            version: reference.resolvedVersion,
            projects: new Set(),
            directIn: new Set(),
          };
          entry.projects.add(name);
          if (direct) entry.directIn.add(name);
          packages.set(key, entry);
        }
      }
    }
  }
  return { packages, projects };
}

// Packages that `dotnet publish` puts into the image, read from the published *.deps.json files.
function imagePackages() {
  const dir = mkdtempSync(join(tmpdir(), 'crm-third-party-'));
  try {
    const keys = new Set();
    for (const project of imageProjects) {
      const out = join(dir, project);
      run('dotnet', [
        'publish', `apps/api/src/${project}/${project}.csproj`,
        '--configuration', 'Release', '--no-restore', '--output', out, '-p:UseAppHost=false',
      ]);
      const deps = JSON.parse(readFileSync(join(out, `${project}.deps.json`), 'utf8'));
      for (const [key, library] of Object.entries(deps.libraries)) {
        if (library.type === 'package') keys.add(key.replace('/', '@').toLowerCase());
      }
    }
    return keys;
  } finally {
    rmSync(dir, { recursive: true, force: true });
  }
}

function collectNuget() {
  log('NuGet: restore, list packages, publish the image projects…');
  run('dotnet', ['restore', solution]);
  run('dotnet', ['tool', 'restore']);
  const { packages, projects } = listPackages();
  const inImage = imagePackages();
  const packagesDir = nugetGlobalPackages();
  const testProjects = projects.filter((name) => name.endsWith('.Tests'));

  // A library project may resolve an older version of a package the image gets in a newer one;
  // that version reaches only the test projects that resolve it too, or nothing at all.
  const imageIds = new Set([...packages].filter(([key]) => inImage.has(key)).map(([, entry]) => entry.name.toLowerCase()));
  const result = { image: [], build: [], test: [], tools: [], superseded: 0, projects, testProjects };
  for (const [key, entry] of packages) {
    const usedByTests = [...entry.projects].some((name) => name.endsWith('.Tests'));
    const onlyTests = [...entry.projects].every((name) => name.endsWith('.Tests'));
    let group;
    if (inImage.has(key)) group = 'image';
    else if (onlyTests) group = 'test';
    else if (imageIds.has(entry.name.toLowerCase())) group = usedByTests ? 'test' : null;
    else group = 'build';
    if (!group) {
      result.superseded++;
      continue;
    }
    const { license, basis, problem } = nuspecLicense(packagesDir, entry.name, entry.version);
    const status = group === 'image' ? combinedStatus(license) : separateStatus(license);
    result[group].push({ ...entry, license, basis, problem, status, note: facts.notes[`nuget:${entry.name}`] });
  }

  const manifest = JSON.parse(read(toolsManifest));
  for (const [name, tool] of Object.entries(manifest.tools)) {
    const { license, basis, problem } = nuspecLicense(packagesDir, name, tool.version);
    result.tools.push({ name, version: tool.version, license, basis, problem, status: separateStatus(license), commands: tool.commands });
  }

  for (const group of ['image', 'build', 'test', 'tools']) result[group].sort(byName);
  return result;
}

// --- Docker images and OS packages --------------------------------------------

function dockerStages(path) {
  const text = read(path).replace(/\\\r?\n/g, ' ');
  const stages = [];
  for (const line of text.split(/\r?\n/)) {
    const from = line.match(/^\s*FROM\s+(?:--platform=\S+\s+)?(\S+)(?:\s+AS\s+(\S+))?/i);
    if (from) {
      stages.push({ image: from[1], name: from[2] ?? '', apk: [] });
      continue;
    }
    const apk = line.match(/\bapk\s+add\b(.*)/);
    if (apk && stages.length > 0) stages.at(-1).apk.push(...apkArguments(apk[1]));
  }
  return stages;
}

function apkArguments(text) {
  const words = text.split(/&&|;|\|/)[0].trim().split(/\s+/).filter(Boolean);
  const names = [];
  for (let i = 0; i < words.length; i++) {
    if (['--virtual', '-t', '--repository', '-X'].includes(words[i])) i++;
    else if (!words[i].startsWith('-')) names.push(words[i]);
  }
  return names;
}

function imageName(reference) {
  const withoutDigest = reference.split('@')[0];
  const lastSlash = withoutDigest.lastIndexOf('/');
  const colon = withoutDigest.indexOf(':', lastSlash + 1);
  return colon === -1 ? withoutDigest : withoutDigest.slice(0, colon);
}

function imageDigest(reference) {
  try {
    return JSON.parse(run('docker', ['buildx', 'imagetools', 'inspect', reference, '--format', '{{json .Manifest.Digest}}']));
  } catch {
    return null;
  }
}

function parseApkDatabase(text) {
  return text
    .split(/\n\s*\n/)
    .map((block) => Object.fromEntries(block.split('\n').filter((line) => /^[A-Za-z]:/.test(line)).map((line) => [line[0], line.slice(2).trim()])))
    .filter((record) => record.P)
    .map((record) => ({ name: record.P, version: record.V, license: record.L || null, origin: record.o, url: record.U }));
}

function osPackages(image, apk) {
  run('docker', ['pull', '--quiet', image]);
  // Package names are passed as arguments ("$@"), not pasted into the script.
  const install = apk.length > 0 ? 'apk add --no-cache "$@" >/dev/null && ' : '';
  const script = `cat /etc/alpine-release; echo '@@'; cat /lib/apk/db/installed; echo '@@'; ${install}cat /lib/apk/db/installed`;
  const args = ['run', '--rm', '--user', '0', '--entrypoint', 'sh', image, '-c', script, 'sh', ...apk];
  const [release, base, final] = run('docker', args).split('@@\n');
  const fromBase = new Set(parseApkDatabase(base).map((p) => p.name));
  const packages = parseApkDatabase(final).map((p) => {
    const separate = separatePrograms.has(p.name);
    return {
      ...p,
      fromBase: fromBase.has(p.name),
      separate,
      status: separate ? separateStatus(p.license) : combinedStatus(p.license),
      note: facts.notes[`os:${p.name}`],
    };
  });
  const env = JSON.parse(run('docker', ['image', 'inspect', image, '--format', '{{json .Config.Env}}']));
  const versions = Object.fromEntries(env.map((pair) => pair.split('=')).filter(([key]) => key.endsWith('_VERSION')));
  return { alpine: release.trim(), packages: packages.sort(byName), versions };
}

function collectDocker() {
  log('Docker: base images and Alpine packages of the API image…');
  const stages = dockerStages(apiDockerfile);
  const stageNames = new Set(stages.map((stage) => stage.name).filter(Boolean));
  const runtime = stages.at(-1);
  const images = [];
  stages.forEach((stage, index) => {
    if (stageNames.has(stage.image)) return;
    const final = index === stages.length - 1;
    const where = `${code(apiDockerfile)}, стадія ${code(stage.name || String(index + 1))}${final ? ' (фінальна)' : ''}`;
    images.push({ reference: stage.image, where, final });
  });
  for (const file of composeFiles) {
    for (const match of read(file).matchAll(/^\s*image:\s*['"]?([^\s'"]+)/gm)) {
      // The project's own images: the tag comes from .env.
      if (match[1].includes('${')) continue;
      const known = images.find((image) => image.reference === match[1]);
      if (!known) images.push({ reference: match[1], where: code(file), final: false });
      else if (!known.where.includes(code(file))) known.where += `, ${code(file)}`;
    }
  }
  const os = osPackages(runtime.image, runtime.apk);
  for (const image of images) {
    const known = facts.images[imageName(image.reference)];
    image.digest = imageDigest(image.reference);
    image.license = known?.license ?? null;
    image.component = known?.component ?? '';
    image.note = known?.note ?? '';
    image.status = separateStatus(image.license);
    if (image.final && os.versions.DOTNET_VERSION) {
      image.component += ` ${os.versions.DOTNET_VERSION}`;
    }
  }
  return { images, os, runtime };
}

// --- Documentation site (npm) ------------------------------------------------

function collectDocs() {
  log('npm: documentation site packages…');
  const lock = JSON.parse(read(docsLockFile));
  const direct = new Set(Object.keys(lock.packages[''].dependencies ?? {}));
  const packages = new Map();
  for (const [path, entry] of Object.entries(lock.packages)) {
    if (!path || entry.link) continue;
    const name = entry.name ?? path.slice(path.lastIndexOf('node_modules/') + 'node_modules/'.length);
    const key = `${name}@${entry.version}`;
    const existing = packages.get(key);
    const isDirect = direct.has(name) && path === `node_modules/${name}`;
    if (existing) {
      existing.direct ||= isDirect;
      continue;
    }
    const license = typeof entry.license === 'string' ? entry.license : (entry.license?.type ?? null);
    const platform = [...(entry.os ?? []), ...(entry.cpu ?? [])].join(', ');
    packages.set(key, {
      name,
      version: entry.version,
      license,
      direct: isDirect,
      platform,
      status: separateStatus(license),
      note: facts.notes[`docs:${name}`],
    });
  }
  return [...packages.values()].sort(byName);
}

// --- GitHub Actions ----------------------------------------------------------

// The license GitHub detects in the repository, or null when it finds none. Any other failure
// (rate limit, network) stops the script, so a temporary error never reaches the committed list.
async function githubLicense(repository) {
  const headers = { 'User-Agent': 'third-party-notices', Accept: 'application/vnd.github+json' };
  const token = process.env.GITHUB_TOKEN ?? process.env.GH_TOKEN;
  if (token) headers.Authorization = `Bearer ${token}`;
  const response = await fetch(`https://api.github.com/repos/${repository}/license`, { headers });
  if (response.status === 404) return null;
  if (!response.ok) {
    const hint = token ? '' : ' Without a token GitHub allows 60 requests an hour: set GITHUB_TOKEN (for example, to the output of `gh auth token`).';
    throw new Error(`GitHub API: ${response.status} ${response.statusText} for ${repository}.${hint}`);
  }
  const id = (await response.json()).license?.spdx_id;
  return id && id !== 'NOASSERTION' ? id : null;
}

async function collectActions() {
  log('GitHub Actions: workflows and licenses…');
  const actions = new Map();
  const files = readdirSync(join(root, workflowsDir)).filter((name) => /\.ya?ml$/.test(name)).sort();
  for (const file of files) {
    const text = read(`${workflowsDir}/${file}`);
    const uses = /^\s*(?:-\s+)?uses:\s*['"]?([\w.-]+\/[\w.-]+)((?:\/[\w.-]+)*)@([\w.-]+)['"]?(?:\s*#\s*(.*))?$/gm;
    for (const match of text.matchAll(uses)) {
      const [, repository, path, ref, comment] = match;
      const pinned = /^[0-9a-f]{40}$/.test(ref);
      const version = pinned ? `${comment?.trim() || '?'} (${ref.slice(0, 7)})` : ref;
      const entry = actions.get(repository) ?? { name: repository, versions: new Set(), paths: new Set(), workflows: new Set() };
      entry.versions.add(version);
      if (path) entry.paths.add(path.slice(1));
      entry.workflows.add(file);
      actions.set(repository, entry);
    }
  }
  const result = [...actions.values()].sort(byName);
  for (const action of result) {
    action.license = await githubLicense(action.name);
    action.status = separateStatus(action.license);
    action.note = facts.notes[`action:${action.name}`];
  }
  return result;
}

// --- Build tools -------------------------------------------------------------

function collectTools() {
  const versions = {
    'global.json': () => {
      const sdk = JSON.parse(read('global.json')).sdk;
      return `${sdk.version}${sdk.rollForward ? ` (rollForward: ${sdk.rollForward})` : ''}`;
    },
    '.nvmrc': () => read('.nvmrc').trim(),
  };
  return facts.tools.map((tool) => ({ ...tool, version: tool.version ? versions[tool.version]() : '' }));
}

// --- Markdown ----------------------------------------------------------------

const code = (text) => `\`${text}\``;
const link = (text, url) => `[${text}](${url})`;
// Table cells: escape backslashes first, then the pipes that would split the cell.
const cell = (text) => String(text ?? '').replace(/\\/g, '\\\\').replace(/\|/g, '\\|').replace(/\r?\n/g, ' ');

// Ukrainian plural: plural(5, 'пакет', 'пакети', 'пакетів') -> '5 пакетів'.
function plural(count, one, few, many) {
  const tens = count % 100;
  const units = count % 10;
  const word = tens >= 11 && tens <= 14 ? many : units === 1 ? one : units >= 2 && units <= 4 ? few : many;
  return `${count} ${word}`;
}

function table(headers, rows) {
  return [
    `| ${headers.join(' | ')} |`,
    `| ${headers.map(() => '---').join(' | ')} |`,
    ...rows.map((row) => `| ${row.map(cell).join(' | ')} |`),
  ].join('\n');
}

function licenseCell(component) {
  if (!component.license) return `**невідома** — ${component.problem ?? 'ліцензію не знайдено'}`;
  const basis = component.basis ? ` (${component.basis})` : '';
  const mark = component.status === 'ok' ? '' : ' ⚠️';
  return `${code(component.license)}${basis}${mark}`;
}

function licenseSummary(components) {
  const counts = new Map();
  for (const component of components) {
    const license = component.license ?? 'невідома';
    counts.set(license, (counts.get(license) ?? 0) + 1);
  }
  return [...counts]
    .sort((a, b) => b[1] - a[1] || compareText(a[0], b[0]))
    .map(([license, count]) => `${code(license)} — ${count}`)
    .join(', ');
}

function directCell(entry, nuget) {
  const direct = [...entry.directIn];
  if (direct.length === 0) return 'транзитивна';
  if (direct.length === nuget.projects.length) return 'усі проєкти';
  if (direct.length === nuget.testProjects.length && direct.every((name) => name.endsWith('.Tests'))) return 'усі тестові проєкти';
  return direct.sort(compareText).join(', ');
}

function nugetTable(packages, nuget) {
  return table(
    ['Пакет', 'Версія', 'Ліцензія', 'Пряма залежність'],
    packages.map((p) => [
      link(p.name, `https://www.nuget.org/packages/${p.name}/${p.version}`),
      p.version,
      licenseCell(p),
      directCell(p, nuget),
    ]),
  );
}

function notesList(components, label) {
  const notes = components.filter((c) => c.note).map((c) => `- **${code(label(c))}.** ${c.note}`);
  return notes.length > 0 ? `\n\n${notes.join('\n')}` : '';
}

function problemsOf(sections) {
  const problems = [];
  for (const [title, components, label] of sections) {
    for (const component of components) {
      if (component.status === 'ok') continue;
      const reason = {
        incompatible: `ліцензія ${code(component.license)} не входить до сумісних з AGPL-3.0-or-later`,
        'not-free': `ліцензія ${code(component.license)} не входить до відомих вільних`,
        unknown: component.problem ?? 'ліцензію не знайдено',
      }[component.status];
      problems.push(`- **${title}**, ${code(label(component))}: ${reason}.`);
    }
  }
  return problems;
}

function render({ nuget, docker, docs, actions, tools }) {
  const { images, os, runtime } = docker;
  const directNuget = new Set([...nuget.image, ...nuget.build, ...nuget.test].filter((p) => p.directIn.size > 0).map((p) => p.name.toLowerCase()));
  const nugetLabel = (p) => `${p.name} ${p.version}`;
  const problems = problemsOf([
    ['NuGet, образ API', nuget.image, nugetLabel],
    ['NuGet, збірка', nuget.build, nugetLabel],
    ['NuGet, тести', nuget.test, nugetLabel],
    ['Інструменти .NET', nuget.tools, nugetLabel],
    ['Docker-образи', images, (i) => i.reference],
    ['Пакети ОС', os.packages, (p) => `${p.name} ${p.version}`],
    ['Сайт документації', docs, (p) => `${p.name} ${p.version}`],
    ['GitHub Actions', actions, (a) => a.name],
  ]);
  const separate = os.packages.filter((p) => p.separate);
  const linkedOs = os.packages.filter((p) => !p.separate);
  const separateOther = separate.filter((p) => !licenseIn(p.license, compatible));
  const separateLicenses = [...new Set(separateOther.map((p) => p.license))].sort(compareText).map(code).join(', ');
  const docsDirect = docs.filter((p) => p.direct);

  const lines = [];
  const add = (...blocks) => lines.push(...blocks.flatMap((block) => [block, '']));

  add(
    '# Сторонні компоненти',
    '<!-- Generated by scripts/third-party-notices.mjs (`just third-party`). Do not edit by hand. -->',
    'Перелік сторонніх компонентів серверної частини CRM «Явір» та їхніх ліцензій. Ліцензія самого проєкту — AGPL-3.0-or-later, див. [LICENSE](LICENSE).',
    `> Файл згенеровано командою ${code('just third-party')} (скрипт ${link(code('scripts/third-party-notices.mjs'), 'scripts/third-party-notices.mjs')}). Не редагуйте його вручну: перегенеруйте після зміни залежностей, а відомості, яких немає в метаданих пакетів, вносьте в ${link(code('scripts/third-party-notices.json'), 'scripts/third-party-notices.json')}.`,
  );

  add(
    '## Що охоплює перелік',
    table(
      ['Група', 'Компонентів', 'Звідки взято'],
      [
        ['[Пакети NuGet в образі API](#1-пакети-nuget-в-образі-api)', nuget.image.length, `${code('*.deps.json')} після ${code('dotnet publish')} проєктів ${imageProjects.map(code).join(' і ')}`],
        ['[Пакети NuGet для збірки](#2-пакети-nuget-для-збірки)', nuget.build.length, `${code('dotnet list package --include-transitive')}, проєкти без тестів`],
        ['[Пакети NuGet для тестів](#3-пакети-nuget-для-тестів)', nuget.test.length, `те саме, лише тестові проєкти (${code('*.Tests')})`],
        ['[Інструменти .NET](#4-інструменти-net)', nuget.tools.length, code(toolsManifest)],
        ['[Docker-образи](#5-docker-образи)', images.length, [apiDockerfile, ...composeFiles].map(code).join(', ')],
        ['[Пакети ОС в образі API](#6-пакети-ос-в-образі-api)', os.packages.length, `${code('/lib/apk/db/installed')} базового образу після ${code('apk add')} з Dockerfile`],
        ['[Сайт документації](#7-сайт-документації)', docs.length, code(docsLockFile)],
        ['[GitHub Actions](#8-github-actions)', actions.length, `${code(workflowsDir)}, ліцензії — з API GitHub`],
      ],
    ),
    `Пакети NuGet подано разом із транзитивними; прямих залежностей — ${directNuget.size}. Один пакет може бути в переліку у двох версіях, якщо різні проєкти отримують різні версії.${nuget.superseded > 0 ? ` Не показано старіших версій пакетів, які бачать лише бібліотечні проєкти (${nuget.superseded}): в образ потрапляє новіша версія з розділу 1.` : ''}`,
    'Не входять:',
    [
      `- вебклієнт ${code('apps/web')}: його пакети npm і образ ${code('apps/web/Dockerfile')} — у переліку команди вебклієнта;`,
      '- сервіси й програми, на яких працюють стенди (Cloudflare, Traefik, cloudflared тощо), — вони описані разом із серверною інфраструктурою;',
      '- програми, потрібні для збірки й запуску, — коротко в розділі [«Інструменти збірки й запуску»](#9-інструменти-збірки-й-запуску).',
    ].join('\n'),
  );

  add(
    '## Сумісність з AGPL-3.0-or-later',
    'Компоненти образу API компонуються з кодом проєкту, тому їхні ліцензії мають бути сумісні з AGPL-3.0-or-later: дозвільні ліцензії (MIT, BSD, Apache-2.0, PostgreSQL тощо), слабкий копілефт (LGPL, MPL-2.0) і GPL-2.0-or-later та GPL-3.0. Список сумісних ліцензій — у полі `policy` файла `scripts/third-party-notices.json`. Окремі програми в образі, компоненти збірки, тестів, CI та сайту документації з кодом системи не поєднуються, тож для них досить, щоб ліцензія була відома й вільна.',
    problems.length === 0
      ? `**Висновок:** несумісних з AGPL-3.0-or-later або невідомих ліцензій не знайдено. ${plural(nuget.image.length, 'пакет', 'пакети', 'пакетів')} NuGet в образі й ${plural(linkedOs.length, 'пакет', 'пакети', 'пакетів')} ОС, з якими працює процес API (бібліотеки й дані), мають сумісні ліцензії.${separateOther.length > 0 ? ` ${plural(separateOther.length, 'пакет', 'пакети', 'пакетів')} ОС під ${separateLicenses} — окремі програми базової системи Alpine: з кодом API вони не компонуються (агрегація).` : ''}`
      : `**Висновок:** знайдено компоненти, які треба перевірити (${problems.length}):\n\n${problems.join('\n')}`,
    '### Що потребує уваги',
    facts.attention.map((item) => `- ${item}`).join('\n'),
  );

  add(
    '## 1. Пакети NuGet в образі API',
    `Бібліотеки, які ${code('dotnet publish')} кладе в образ разом із кодом API (${code('Crm.Api')}) і адміністративної утиліти ${code('yavir')} (${code('Crm.Cli')}). Ліцензії: ${licenseSummary(nuget.image)}.`,
    nugetTable(nuget.image, nuget) + notesList(nuget.image, (p) => p.name),
  );

  add(
    '## 2. Пакети NuGet для збірки',
    `Аналізатори коду, генератори коду, інструменти EF Core і генерація ${code('openapi.json')}: працюють лише під час збірки, в образ не потрапляють. Ліцензії: ${licenseSummary(nuget.build)}.`,
    nugetTable(nuget.build, nuget) + notesList(nuget.build, (p) => p.name),
  );

  add(
    '## 3. Пакети NuGet для тестів',
    `Тестові фреймворки та їхні залежності: використовуються лише в тестових проєктах і в образ не потрапляють. Ліцензії: ${licenseSummary(nuget.test)}.`,
    nugetTable(nuget.test, nuget) + notesList(nuget.test, (p) => p.name),
  );

  add(
    '## 4. Інструменти .NET',
    `Локальні інструменти з ${code(toolsManifest)}; встановлюються командою ${code('dotnet tool restore')}.`,
    table(
      ['Пакет', 'Версія', 'Ліцензія', 'Команда'],
      nuget.tools.map((t) => [link(t.name, `https://www.nuget.org/packages/${t.name}/${t.version}`), t.version, licenseCell(t), t.commands.map(code).join(', ')]),
    ),
  );

  add(
    '## 5. Docker-образи',
    'Digest — стан на момент генерації переліку: теги на зразок `10.0-alpine` отримують оновлення, тож після перегенерації digest може змінитися.',
    table(
      ['Образ', 'Де використовується', 'Основний компонент', 'Ліцензія', 'Примітка'],
      images.map((i) => [
        code(i.reference) + (i.digest ? `<br>${code(i.digest)}` : ''),
        i.where,
        i.component,
        licenseCell(i),
        i.note,
      ]),
    ),
  );

  add(
    '## 6. Пакети ОС в образі API',
    `Пакети Alpine Linux ${os.alpine} у фінальному образі API: з базового образу ${code(runtime.image)} і встановлені в ${code(apiDockerfile)} командою ${code(`apk add ${runtime.apk.join(' ')}`)} разом із залежностями. Ліцензії — як їх указує Alpine. «${facts.os.separatePrograms.label}» — ${facts.os.separatePrograms.reason}; решта — бібліотеки й дані, з якими працює процес API.`,
    table(
      ['Пакет', 'Версія', 'Ліцензія', 'Звідки', 'Примітка'],
      os.packages.map((p) => [
        link(p.name, p.url || `https://pkgs.alpinelinux.org/packages?name=${encodeURIComponent(p.name)}`),
        p.version,
        licenseCell(p),
        p.fromBase ? 'базовий образ' : code('apk add'),
        [p.separate ? `${facts.os.separatePrograms.label}.` : '', p.note ?? ''].filter(Boolean).join(' '),
      ]),
    ),
  );

  add(
    '## 7. Сайт документації',
    `Пакети npm сайту документації (${code('docs/')}, Astro і Starlight). Вони потрібні лише для збірки сайту, який публікується на GitHub Pages; у систему та її образи не входять. На сайт потрапляють клієнтські скрипти Astro, Starlight і Pagefind та бандл Scalar для довідника API. Ліцензії всіх ${docs.length} пакетів: ${licenseSummary(docs)}.`,
    'Прямі залежності:',
    table(
      ['Пакет', 'Версія', 'Ліцензія'],
      docsDirect.map((p) => [link(p.name, `https://www.npmjs.com/package/${p.name}/v/${p.version}`), p.version, licenseCell(p)]),
    ) + notesList(docs, (p) => p.name),
    `<details>\n<summary>Усі пакети разом із транзитивними (${docs.length})</summary>\n`,
    table(
      ['Пакет', 'Версія', 'Ліцензія', 'Лише для платформи'],
      docs.map((p) => [link(p.name, `https://www.npmjs.com/package/${p.name}/v/${p.version}`), p.version, licenseCell(p), p.platform]),
    ),
    '</details>',
  );

  add(
    '## 8. GitHub Actions',
    'Дії з workflow CI, документації та перевірки назв PR. Працюють лише на GitHub і разом із системою не розповсюджуються.',
    table(
      ['Дія', 'Версія', 'Workflow', 'Ліцензія'],
      actions.map((a) => [
        link(a.name, `https://github.com/${a.name}`) + (a.paths.size > 0 ? ` (${[...a.paths].sort(compareText).map(code).join(', ')})` : ''),
        [...a.versions].sort(compareText).join(', '),
        [...a.workflows].sort(compareText).map(code).join(', '),
        licenseCell(a),
      ]),
    ) + notesList(actions, (a) => a.name),
  );

  add(
    '## 9. Інструменти збірки й запуску',
    'Програми, які треба встановити, щоб зібрати й запустити систему. У систему не входять.',
    table(
      ['Програма', 'Версія', 'Ліцензія', 'Для чого'],
      tools.map((t) => [link(t.name, t.url), t.version ? code(t.version) : '', code(t.license), t.note]),
    ),
  );

  add(
    '## Обов\'язкові повідомлення',
    `Ліцензії ${facts.acknowledgements.map((a) => a.component).join(' і ')} (у нативній бібліотеці SkiaSharp в образі API) вимагають, щоб документація до бінарних копій містила такі фрази:`,
    facts.acknowledgements.map((a) => `> ${a.text}`).join('\n>\n'),
  );

  add(
    '## Як оновити перелік',
    `Після додавання, видалення або оновлення залежностей і перед передачею версії: ${code('just third-party')}, потім закомітити ${code(outputFile)}. Потрібні .NET SDK, запущений Docker і доступ до мережі. Скрипт:`,
    [
      `1. Виконує ${code('dotnet restore')} і ${code('dotnet list package --include-transitive')} для ${code(solution)}, публікує ${imageProjects.map(code).join(' і ')} так само, як ${code(apiDockerfile)}, і за ${code('*.deps.json')} відокремлює пакети образу від пакетів збірки й тестів.`,
      `2. Бере ліцензії з ${code('.nuspec')} у кеші NuGet. Пакет із файлом ліцензії замість SPDX-виразу перевіряється за SHA-256 тексту: новий або змінений файл з'являється в розділі «Сумісність» як невідома ліцензія, доки його не перевірять і не додадуть у ${code('scripts/third-party-notices.json')}.`,
      `3. Запускає базовий образ фінальної стадії ${code(apiDockerfile)}, виконує в ньому ті самі ${code('apk add')} і читає ${code('/lib/apk/db/installed')}.`,
      `4. Читає ${code(docsLockFile)} і ${code(workflowsDir)}; ліцензії дій бере з API GitHub (змінна ${code('GITHUB_TOKEN')} знімає ліміт запитів).`,
      `5. Перевіряє кожну ліцензію за списком сумісних і позначає ⚠️ компоненти, які треба розібрати вручну.`,
    ].join('\n'),
  );

  return `${lines.join('\n').replace(/\n{3,}/g, '\n\n').trim()}\n`;
}

// --- Main --------------------------------------------------------------------

try {
  const nuget = collectNuget();
  const docker = collectDocker();
  const docs = collectDocs();
  const actions = await collectActions();
  const tools = collectTools();
  writeFileSync(join(root, outputFile), render({ nuget, docker, docs, actions, tools }));
  log(`Wrote ${outputFile}`);
} catch (error) {
  // Setting the exit code instead of rethrowing lets pending fetch handles close cleanly on Windows.
  log(`${outputFile} was not changed: ${error.message}`);
  process.exitCode = 1;
}
