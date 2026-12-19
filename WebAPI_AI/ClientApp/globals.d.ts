// Globals provided by classic <script> tags loaded in Views/Home/Index.cshtml
// (marked UMD, DOMPurify, highlight.js). Minimal typings for chat.ts usage.

interface MarkedParseOptions {
    breaks?: boolean;
    async?: boolean;
}

interface MarkedStatic {
    parse(markdown: string, options?: MarkedParseOptions): string;
}

interface DomPurifyStatic {
    sanitize(dirty: string): string;
}

interface HighlightJsStatic {
    highlightElement(element: Element): void;
}

declare const marked: MarkedStatic;
declare const DOMPurify: DomPurifyStatic;
declare const hljs: HighlightJsStatic;