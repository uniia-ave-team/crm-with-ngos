import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { TranslatePipe, TranslateService, TranslationObject, provideTranslateService } from '@ngx-translate/core';

import uk from '../../../assets/i18n/uk.json';
import { PluralKeyPipe, pluralKey } from './plural-key.pipe';

@Component({
  template: `<p>{{ 'planner.task.unreadComments' | pluralKey: count() | translate: { count: count() } }}</p>`,
  imports: [PluralKeyPipe, TranslatePipe],
})
class HostComponent {
  readonly count = signal(1);
}

describe('pluralKey', () => {
  const key = 'planner.task.unreadComments';

  /** Обрана мова `language`, запасна — українська з усіма рядками; `extra` — файли інших мов. */
  function start(language = 'uk', extra: Record<string, TranslationObject> = {}): TranslateService {
    TestBed.configureTestingModule({ providers: [provideTranslateService({ lang: language, fallbackLang: 'uk' })] });
    const translate = TestBed.inject(TranslateService);
    translate.setTranslation('uk', uk);
    for (const [code, translations] of Object.entries(extra)) {
      translate.setTranslation(code, translations);
    }
    translate.use(language);
    return translate;
  }

  const text = (translate: TranslateService, count: number) => translate.instant(pluralKey(translate, key, count), { count }) as string;

  it.each([
    [1, '1 новий коментар'],
    [2, '2 нові коментарі'],
    [3, '3 нові коментарі'],
    [4, '4 нові коментарі'],
    [5, '5 нових коментарів'],
    [10, '10 нових коментарів'],
    [11, '11 нових коментарів'],
    [12, '12 нових коментарів'],
    [14, '14 нових коментарів'],
    [20, '20 нових коментарів'],
    [21, '21 новий коментар'],
    [22, '22 нові коментарі'],
    [25, '25 нових коментарів'],
    [100, '100 нових коментарів'],
    [101, '101 новий коментар'],
    [111, '111 нових коментарів'],
    [112, '112 нових коментарів'],
    [1001, '1001 новий коментар'],
  ])('declines the new comments in Ukrainian: %i', (count, expected) => {
    expect(text(start(), count)).toBe(expected);
  });

  it('has a form in the Ukrainian file for every category of the Ukrainian rules', () => {
    const categories = new Intl.PluralRules('uk').resolvedOptions().pluralCategories;
    expect(Object.keys(uk.planner.task.unreadComments).sort()).toEqual([...categories].sort());
  });

  it.each(['en', 'be', 'crh'])('keeps the Ukrainian forms and rules while the file of the chosen language (%s) has no such key', (language) => {
    const translate = start(language, { [language]: { name: 'Інша' } });
    expect([1, 2, 5, 11, 21].map((count) => text(translate, count))).toEqual([
      '1 новий коментар',
      '2 нові коментарі',
      '5 нових коментарів',
      '11 нових коментарів',
      '21 новий коментар',
    ]);
  });

  it('follows the rules of the chosen language once its file has the forms', () => {
    const forms = { one: '{{count}} new comment', other: '{{count}} new comments' };
    const translate = start('en', { en: { planner: { task: { unreadComments: forms } } } });
    expect([1, 2, 5, 11, 21].map((count) => text(translate, count))).toEqual(['1 new comment', '2 new comments', '5 new comments', '11 new comments', '21 new comments']);
  });

  it('takes «other» when the file has no form for the category, or the rules of the language are unknown', () => {
    const partial = start('be', { be: { planner: { task: { unreadComments: { one: '{{count}} новы каментарый', other: '{{count}} новых каментарыяў' } } } } });
    expect(pluralKey(partial, key, 21)).toBe(`${key}.one`);
    expect(pluralKey(partial, key, 2)).toBe(`${key}.other`);
    TestBed.resetTestingModule();
    const unknown = start('zz-unknown', { 'zz-unknown': { planner: { task: { unreadComments: { one: 'x', other: 'y' } } } } });
    expect(pluralKey(unknown, key, 1)).toBe(`${key}.other`);
  });

  it('gives the «other» key when no file has the forms', () => {
    expect(pluralKey(start(), 'no.such.key', 3)).toBe('no.such.key.other');
  });

  it('works as a pipe before «translate», following the number and the language', () => {
    const translate = start('en', { en: { name: 'English' } });
    const fixture = TestBed.createComponent(HostComponent);
    const shown = () => {
      fixture.detectChanges();
      return (fixture.nativeElement as HTMLElement).textContent?.trim();
    };
    expect(shown()).toBe('1 новий коментар');
    fixture.componentInstance.count.set(3);
    expect(shown()).toBe('3 нові коментарі');
    translate.setTranslation('en', { planner: { task: { unreadComments: { one: '{{count}} new comment', other: '{{count}} new comments' } } } }, true);
    expect(shown()).toBe('3 new comments');
  });
});
