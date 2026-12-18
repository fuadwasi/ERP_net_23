import { DOCUMENT } from '@angular/common';
import { Injectable, effect, inject } from '@angular/core';
import { EN_TO_BN } from './dom-translations';
import { I18nService } from './i18n.service';

interface TranslatedText {
  original: string;
  translated: string;
}

interface TranslatedAttribute {
  original: string;
  translated: string;
}

/**
 * Localizes legacy/hard-coded UI labels when Bangla is selected.
 *
 * Most ERP screens were authored with inline English labels. New screens use
 * i18n.t(...), while this service provides a deterministic English->Bangla
 * safety net for existing static labels, table headers, buttons, form labels
 * and placeholder/ARIA attributes without translating user data or codes.
 * Switching back to English restores exact original DOM values.
 */
@Injectable({ providedIn: 'root' })
export class DomLocalizationService {
  private readonly document = inject(DOCUMENT);
  private readonly i18n = inject(I18nService);
  private readonly translatedText = new WeakMap<Text, TranslatedText>();
  private readonly translatedAttrs = new WeakMap<Element, Map<string, TranslatedAttribute>>();
  private readonly addedOptionValue = new WeakSet<Element>();
  private readonly skipTags = new Set([
    'SCRIPT',
    'STYLE',
    'CODE',
    'PRE',
    'TEXTAREA',
    'NOSCRIPT',
    'SVG',
  ]);
  private readonly attrNames = ['placeholder', 'aria-label', 'title'];
  private observer: MutationObserver | null = null;
  private started = false;

  constructor() {
    effect(() => {
      const locale = this.i18n.locale();
      if (this.started) this.applyLocale(locale);
    });
  }

  start(): void {
    if (this.started) return;
    const doc = this.document;
    if (!doc.body) return;
    this.started = true;
    this.observer = new MutationObserver((mutations) => this.handleMutations(mutations));
    this.observe();
    this.applyLocale(this.i18n.locale());
  }

  private observe(): void {
    if (!this.observer || !this.document.body) return;
    this.observer.observe(this.document.body, {
      subtree: true,
      childList: true,
      characterData: true,
      attributes: true,
      attributeFilter: this.attrNames,
    });
  }

  private applyLocale(locale: string): void {
    this.observer?.disconnect();
    try {
      const body = this.document.body;
      if (!body) return;
      if (locale === 'bn-BD') {
        this.translateSubtree(body);
      } else {
        this.restoreSubtree(body);
      }
    } finally {
      this.observe();
    }
  }

  private handleMutations(mutations: MutationRecord[]): void {
    if (this.i18n.locale() !== 'bn-BD') return;
    for (const mutation of mutations) {
      if (mutation.type === 'characterData') {
        if (mutation.target.nodeType === Node.TEXT_NODE) {
          this.translateTextNode(mutation.target as Text);
        }
      } else if (mutation.type === 'attributes' && mutation.target.nodeType === Node.ELEMENT_NODE) {
        const element = mutation.target as Element;
        if (mutation.attributeName) this.translateAttribute(element, mutation.attributeName);
      } else if (mutation.type === 'childList') {
        for (const node of Array.from(mutation.addedNodes)) {
          this.translateSubtree(node);
        }
      }
    }
  }

  private translateSubtree(root: Node): void {
    if (root.nodeType === Node.TEXT_NODE) {
      this.translateTextNode(root as Text);
      return;
    }
    if (root.nodeType !== Node.ELEMENT_NODE && root.nodeType !== Node.DOCUMENT_FRAGMENT_NODE)
      return;
    if (root.nodeType === Node.ELEMENT_NODE && this.shouldSkip(root as Element)) return;

    for (const element of [
      root as Element,
      ...Array.from((root as Element).querySelectorAll?.('*') ?? []),
    ]) {
      if (!element || element.nodeType !== Node.ELEMENT_NODE || this.shouldSkip(element)) continue;
      for (const attr of this.attrNames) this.translateAttribute(element, attr);
    }

    const doc = this.document;
    const walker = doc.createTreeWalker(root, NodeFilter.SHOW_TEXT, {
      acceptNode: (node) => {
        const parent = node.parentElement;
        if (!parent || this.shouldSkip(parent)) return NodeFilter.FILTER_REJECT;
        return node.nodeValue && node.nodeValue.trim()
          ? NodeFilter.FILTER_ACCEPT
          : NodeFilter.FILTER_REJECT;
      },
    });
    const textNodes: Text[] = [];
    let current: Node | null;
    while ((current = walker.nextNode())) textNodes.push(current as Text);
    for (const text of textNodes) this.translateTextNode(text);
  }

  private restoreSubtree(root: Node): void {
    if (root.nodeType === Node.TEXT_NODE) {
      this.restoreTextNode(root as Text);
      return;
    }
    if (root.nodeType !== Node.ELEMENT_NODE && root.nodeType !== Node.DOCUMENT_FRAGMENT_NODE)
      return;
    const elements = [
      root as Element,
      ...Array.from((root as Element).querySelectorAll?.('*') ?? []),
    ];
    for (const element of elements) {
      if (!element || element.nodeType !== Node.ELEMENT_NODE) continue;
      this.restoreAttributes(element);
      if (this.addedOptionValue.has(element)) {
        this.addedOptionValue.delete(element);
        element.removeAttribute('value');
      }
    }

    const walker = this.document.createTreeWalker(root, NodeFilter.SHOW_TEXT);
    const textNodes: Text[] = [];
    let current: Node | null;
    while ((current = walker.nextNode())) textNodes.push(current as Text);
    for (const text of textNodes) this.restoreTextNode(text);
  }

  private translateTextNode(node: Text): void {
    const parent = node.parentElement;
    if (!parent || this.shouldSkip(parent)) return;
    const value = node.nodeValue;
    if (value == null || !/[A-Za-z]/.test(value)) return;
    const previous = this.translatedText.get(node);
    if (previous && previous.translated === value) return;

    const match = /^(\s*)([\s\S]*?)(\s*)$/.exec(value);
    const core = match?.[2] ?? '';
    if (!core) return;
    const key = this.normalize(core);
    const translatedCore = this.translate(key);
    if (!translatedCore || translatedCore === key) return;

    if (parent.tagName === 'OPTION' && !parent.hasAttribute('value')) {
      parent.setAttribute('value', key);
      this.addedOptionValue.add(parent);
    }

    const translated = (match?.[1] ?? '') + translatedCore + (match?.[3] ?? '');
    this.translatedText.set(node, { original: value, translated });
    node.nodeValue = translated;
  }

  private restoreTextNode(node: Text): void {
    const previous = this.translatedText.get(node);
    if (!previous) return;
    if (node.nodeValue === previous.translated) node.nodeValue = previous.original;
    this.translatedText.delete(node);
  }

  private translateAttribute(element: Element, attr: string): void {
    if (this.shouldSkip(element)) return;
    const value = element.getAttribute(attr);
    if (!value || !/[A-Za-z]/.test(value)) return;
    const previous = this.translatedAttrs.get(element)?.get(attr);
    if (previous && previous.translated === value) return;

    const match = /^(\s*)([\s\S]*?)(\s*)$/.exec(value);
    const core = match?.[2] ?? '';
    if (!core) return;
    const key = this.normalize(core);
    const translatedCore = this.translate(key);
    if (!translatedCore || translatedCore === key) return;

    const translated = (match?.[1] ?? '') + translatedCore + (match?.[3] ?? '');
    let attrs = this.translatedAttrs.get(element);
    if (!attrs) {
      attrs = new Map();
      this.translatedAttrs.set(element, attrs);
    }
    attrs.set(attr, { original: value, translated });
    element.setAttribute(attr, translated);
  }

  private restoreAttributes(element: Element): void {
    const attrs = this.translatedAttrs.get(element);
    if (!attrs) return;
    for (const [attr, previous] of attrs.entries()) {
      if (element.getAttribute(attr) === previous.translated) {
        element.setAttribute(attr, previous.original);
      }
    }
    this.translatedAttrs.delete(element);
  }

  private shouldSkip(element: Element): boolean {
    if (!element || element.nodeType !== Node.ELEMENT_NODE) return false;
    if (this.skipTags.has(element.tagName)) return true;
    if (element.hasAttribute('data-no-localize') || element.getAttribute('translate') === 'no')
      return true;
    if (element.classList.contains('code-block') || element.classList.contains('notranslate'))
      return true;
    return !!element.closest(
      'code, pre, script, style, textarea, [data-no-localize], .notranslate',
    );
  }

  private normalize(value: string): string {
    return value.replace(/\s+/g, ' ').trim();
  }

  private translate(key: string): string | null {
    const direct = EN_TO_BN[key];
    if (direct) return direct;

    const searchMatch = /^Search (.+)$/.exec(key);
    if (searchMatch) {
      const rest = EN_TO_BN[searchMatch[1]] ?? searchMatch[1];
      return `অনুসন্ধান ${rest}`;
    }

    const themeMatch = /^Theme set to (.+)$/.exec(key);
    if (themeMatch) {
      const theme = EN_TO_BN[themeMatch[1]] ?? themeMatch[1];
      return `থিম ${theme} সেট করা হয়েছে`;
    }

    const currentThemeMatch = /^Current theme: (.+)$/.exec(key);
    if (currentThemeMatch) {
      const theme = EN_TO_BN[currentThemeMatch[1]] ?? currentThemeMatch[1];
      return `বর্তমান থিম: ${theme}`;
    }

    const holidaysMatch = /^Loaded (\d+) holiday\(s\) for calendar version (.+)$/.exec(key);
    if (holidaysMatch) {
      return `ক্যালেন্ডার সংস্করণ ${holidaysMatch[2]}-এর জন্য ${holidaysMatch[1]}টি ছুটি লোড হয়েছে`;
    }

    const numericLabel = /^(Current|Dead letters|Failed|Hits|Misses|Total): (\d+)$/.exec(key);
    if (numericLabel) {
      const labels: Record<string, string> = {
        Current: 'বর্তমান',
        'Dead letters': 'ডেড লেটার',
        Failed: 'ব্যর্থ',
        Hits: 'হিট',
        Misses: 'মিস',
        Total: 'মোট',
      };
      return `${labels[numericLabel[1]]}: ${numericLabel[2]}`;
    }

    const samplesMatch = /^Latest (\d+) samples \(auto-refresh every 10s\)$/.exec(key);
    if (samplesMatch) {
      return `সর্বশেষ ${samplesMatch[1]}টি নমুনা (প্রতি ১০ সেকেন্ডে অটো-রিফ্রেশ)`;
    }

    const heartbeatMatch = /^(Fresh|Stale) \/ (\d+)s$/.exec(key);
    if (heartbeatMatch) {
      return `${EN_TO_BN[heartbeatMatch[1]] ?? heartbeatMatch[1]} / ${heartbeatMatch[2]}s`;
    }

    const countryLine = /^Country (.+) · Currency (.+) · Status (.+)$/.exec(key);
    if (countryLine) {
      return `দেশ ${countryLine[1]} · মুদ্রা ${countryLine[2]} · অবস্থা ${EN_TO_BN[countryLine[3]] ?? countryLine[3]}`;
    }

    const platformDefaultVersion = /^PlatformDefault v(\d+)$/.exec(key);
    if (platformDefaultVersion) {
      return `প্ল্যাটফর্ম ডিফল্ট v${platformDefaultVersion[1]}`;
    }

    const entityRef = /^(User|Tenant|Invitation) ([0-9a-fA-F-]{8,})$/.exec(key);
    if (entityRef) {
      const labels: Record<string, string> = {
        User: 'ব্যবহারকারী',
        Tenant: 'টেন্যান্ট',
        Invitation: 'আমন্ত্রণ',
      };
      return `${labels[entityRef[1]]} ${entityRef[2]}`;
    }

    const codePrefixMatch = /^[A-Z][A-Z0-9_]+:\s*(.+)$/.exec(key);
    if (codePrefixMatch) {
      const rest = codePrefixMatch[1].trim();
      const translatedRest = EN_TO_BN[rest];
      if (translatedRest) return translatedRest;
      // Backend errors may already arrive localized with a stable technical code prefix.
      if (/[\u0980-\u09FF]/.test(rest)) return rest;
    }

    return null;
  }
}
