import { useLayoutEffect } from 'react';
import { useLanguage } from './LanguageProvider';

const ATTRIBUTES = ['placeholder', 'title', 'aria-label', 'alt'] as const;
const SKIP_TAGS = new Set(['SCRIPT', 'STYLE', 'CODE', 'PRE', 'TEXTAREA']);
type TranslationState = { source: string; rendered: string };
const textStates = new WeakMap<Text, TranslationState>();
const attributeStates = new WeakMap<Element, Map<string, TranslationState>>();

function isOptedOut(element: Element | null) {
  return !element || element.closest('[data-i18n-skip="true"]') !== null;
}

function shouldSkipText(element: Element | null) {
  return isOptedOut(element) || (element ? SKIP_TAGS.has(element.tagName) : true);
}

export function DocumentTranslator() {
  const { language, translate } = useLanguage();

  useLayoutEffect(() => {
    const translateTextNode = (node: Text) => {
      const parent = node.parentElement;
      if (shouldSkipText(parent)) return;

      const current = node.nodeValue ?? '';
      let state = textStates.get(node);
      if (!state) {
        state = { source: current, rendered: current };
        textStates.set(node, state);
      } else if (current !== state.source && current !== state.rendered) {
        // React reused this node with new application copy.
        state.source = current;
      }

      const next = translate(state.source);
      state.rendered = next;
      if (current !== next) node.nodeValue = next;
    };

    const translateElement = (element: Element) => {
      if (isOptedOut(element)) return;
      let states = attributeStates.get(element);
      if (!states) {
        states = new Map<string, TranslationState>();
        attributeStates.set(element, states);
      }

      for (const attribute of ATTRIBUTES) {
        const current = element.getAttribute(attribute);
        if (!current) continue;
        let state = states.get(attribute);
        if (!state) {
          state = { source: current, rendered: current };
          states.set(attribute, state);
        } else if (current !== state.source && current !== state.rendered) {
          state.source = current;
        }
        const next = translate(state.source);
        state.rendered = next;
        if (current !== next) element.setAttribute(attribute, next);
      }
    };

    const translateTree = (root: Node) => {
      if (root.nodeType === Node.TEXT_NODE) {
        translateTextNode(root as Text);
        return;
      }
      if (root.nodeType !== Node.ELEMENT_NODE && root.nodeType !== Node.DOCUMENT_NODE && root.nodeType !== Node.DOCUMENT_FRAGMENT_NODE) return;
      if (root instanceof Element) translateElement(root);

      const walker = document.createTreeWalker(root, NodeFilter.SHOW_ELEMENT | NodeFilter.SHOW_TEXT);
      let current = walker.nextNode();
      while (current) {
        if (current.nodeType === Node.TEXT_NODE) translateTextNode(current as Text);
        else translateElement(current as Element);
        current = walker.nextNode();
      }
    };

    translateTree(document.body);

    const observer = new MutationObserver((mutations) => {
      for (const mutation of mutations) {
        if (mutation.type === 'characterData') translateTextNode(mutation.target as Text);
        if (mutation.type === 'attributes') translateElement(mutation.target as Element);
        mutation.addedNodes.forEach(translateTree);
      }
    });

    observer.observe(document.body, {
      subtree: true,
      childList: true,
      characterData: true,
      attributes: true,
      attributeFilter: [...ATTRIBUTES],
    });

    return () => observer.disconnect();
  }, [language, translate]);

  return null;
}
