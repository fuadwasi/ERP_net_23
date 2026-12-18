import { TestBed } from '@angular/core/testing';
import { DomLocalizationService } from './dom-localization.service';
import { I18nService } from './i18n.service';

describe('DomLocalizationService', () => {
  let service: DomLocalizationService;
  let i18n: I18nService;

  beforeEach(() => {
    localStorage.clear();
    document.body.innerHTML = '';
    TestBed.configureTestingModule({});
    service = TestBed.inject(DomLocalizationService);
    i18n = TestBed.inject(I18nService);
  });

  afterEach(() => {
    document.body.innerHTML = '';
  });

  it('translates hard-coded Bangla labels while preserving option values and skipping code blocks', () => {
    document.body.innerHTML = `
      <div>
        <button id="delete">Delete</button>
        <select id="unitType">
          <option>Department</option>
          <option value="x">All statuses</option>
        </select>
        <input id="reason" placeholder="Reason for leave" aria-label="Reason for leave" />
        <code id="code">Delete</code>
        <p id="error">VALIDATION_FAILED: Validation failed.</p>
      </div>`;
    i18n.setLocale('bn-BD', false);
    service.start();

    expect(document.querySelector('#delete')?.textContent?.trim()).toBe('মুছুন');
    const select = document.querySelector('#unitType') as HTMLSelectElement;
    expect(select.options[0].text.trim()).toBe('বিভাগ');
    expect(select.options[0].value).toBe('Department');
    expect(select.options[1].text.trim()).toBe('সব অবস্থা');
    expect(select.options[1].value).toBe('x');
    const input = document.querySelector('#reason') as HTMLInputElement;
    expect(input.getAttribute('placeholder')).toBe('ছুটির কারণ');
    expect(input.getAttribute('aria-label')).toBe('ছুটির কারণ');
    expect(document.querySelector('#code')?.textContent).toBe('Delete');
    expect(document.querySelector('#error')?.textContent?.trim()).toBe('যাচাইকরণ ব্যর্থ হয়েছে।');
  });
});
