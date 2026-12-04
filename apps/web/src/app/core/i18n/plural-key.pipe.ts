import { Pipe, PipeTransform, inject } from '@angular/core';
import { TranslateService, getValue, isDict } from '@ngx-translate/core';

/** Форма, яка має бути в кожній мові: нею пишеться число, для якого окремої форми нема. */
const OTHER = 'other';

const rules = new Map<string, Intl.PluralRules | null>();

/** Правила множини мови `language`; браузер їх не знає — `null` (інакше він мовчки взяв би правила своєї мови). */
function pluralRules(language: string): Intl.PluralRules | null {
  let known = rules.get(language);
  if (known === undefined) {
    try {
      known = Intl.PluralRules.supportedLocalesOf(language).length ? new Intl.PluralRules(language) : null;
    } catch {
      // Код мови, якого `Intl` не розбирає.
      known = null;
    }
    rules.set(language, known);
  }
  return known;
}

/**
 * Ключ форми слова для числа `count`. У мовному файлі під `key` лежать форми за категоріями CLDR
 * (`one`, `few`, `many`, `other`…; `other` обовʼязкова):
 *
 *   "unreadComments": { "one": "{{count}} новий коментар", "few": "{{count}} нові коментарі",
 *                       "many": "{{count}} нових коментарів", "other": "{{count}} нового коментаря" }
 *
 * Категорію обирають правила тієї мови, з файлу якої візьметься текст: обраної, а якщо в її файлі
 * цього ключа нема — запасної (інакше англійські правила обирали б з українських форм). Форми для
 * категорії нема чи правил мови браузер не знає — `other`.
 */
export function pluralKey(translate: TranslateService, key: string, count: number): string {
  for (const language of [translate.getCurrentLang(), translate.getFallbackLang()]) {
    const forms: unknown = language ? getValue(translate.getTranslations(language), key) : undefined;
    if (language && isDict(forms)) {
      const category = pluralRules(language)?.select(count) ?? OTHER;
      return `${key}.${forms[category] !== undefined ? category : OTHER}`;
    }
  }
  return `${key}.${OTHER}`;
}

/**
 * Ключ перекладу з формою слова для числа (див. `pluralKey`); далі — звичайний `translate`:
 *
 *   {{ 'planner.task.unreadComments' | pluralKey: count | translate: { count } }}
 *
 * Не чистий, як і `translate`: ключ залежить ще й від обраної мови та завантажених файлів.
 */
@Pipe({ name: 'pluralKey', pure: false })
export class PluralKeyPipe implements PipeTransform {
  private readonly translate = inject(TranslateService);

  transform(key: string, count: number): string {
    return pluralKey(this.translate, key, count);
  }
}
