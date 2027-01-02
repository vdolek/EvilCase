// The transcript of a file: a Markdown text with a marker on the line before each page, which shows as a separator and
// is written back as it was. What the transcript says is missing is drawn apart.
import { $node, $remark } from '@milkdown/kit/utils';
import { Plugin } from '@milkdown/kit/prose/state';
import { Decoration, DecorationSet } from '@milkdown/kit/prose/view';
import type { MilkdownPlugin } from '@milkdown/kit/ctx';
import type { NodeSchema } from '@milkdown/kit/transformer';
import type { Node as ProseNode } from '@milkdown/kit/prose/model';
import type { NodeView } from '@milkdown/kit/prose/view';

// The three mirror FileTextForm.
const marker = /^<!-- page (\d+) -->$/;
const illegible = '[nečitelné]';
const failedPage = '[stranu se nepodařilo přepsat]';

interface MarkdownNode {
    type: string;
    value?: unknown;
    page?: number;
    children?: MarkdownNode[];
}

// Raw HTML of its own stands in the tree as itself or, by then, alone in a paragraph.
function pageOf(node: MarkdownNode) {
    const html = node.type === 'paragraph' && node.children?.length === 1 ? node.children[0] : node;
    const found = html.type === 'html' && typeof html.value === 'string' ? marker.exec(html.value) : null;
    return found ? Number(found[1]) : null;
}

function markPages(tree: MarkdownNode) {
    tree.children = tree.children?.map((node) => {
        const page = pageOf(node);
        return page === null ? node : { type: 'pageMarker', page };
    });
}

const pageMarker = $node('page_marker', (): NodeSchema => ({
    group: 'block',
    atom: true,
    selectable: false,
    attrs: { page: { default: 1, validate: 'number' } },
    parseDOM: [],
    toDOM: (node) => ['div', { class: 'ec-markdown-page', 'data-page': `Strana ${String(node.attrs.page)}` }],
    parseMarkdown: {
        match: ({ type }) => type === 'pageMarker',
        runner: (state, node, type) => {
            state.addNode(type, { page: node.page as number });
        },
    },
    toMarkdown: {
        match: (node) => node.type.name === 'page_marker',
        runner: (state, node) => {
            state.addNode('html', undefined, `<!-- page ${String(node.attrs.page)} -->`);
        },
    },
}));

// The schema and parsing of a transcript.
export const transcriptPlugins: MilkdownPlugin[] = [
    ...$remark('remarkPageMarkers', () => () => markPages as never),
    pageMarker,
];

// A separator names its page and, with onPage, carries a button; both texts come from the stylesheet, so no search of the
// text finds them.
export function pageView(onPage: (page: number, button: HTMLElement) => void) {
    return (node: ProseNode): NodeView => {
        const dom = document.createElement('div');
        const button = document.createElement('button');
        const page = node.attrs.page as number;
        dom.className = 'ec-markdown-page';
        dom.contentEditable = 'false';
        dom.setAttribute('data-page', `Strana ${String(page)}`);
        button.type = 'button';
        button.className = 'ec-markdown-page-action';
        button.setAttribute('aria-label', 'Přepsat stranu');
        button.setAttribute('aria-haspopup', 'menu');
        button.addEventListener('click', () => {
            onPage(page, button);
        });
        dom.append(button);
        return { dom, stopEvent: () => true, ignoreMutation: () => true };
    };
}

function gapsIn(doc: ProseNode) {
    const found: Decoration[] = [];
    doc.descendants((node, pos) => {
        if (node.type.name === 'paragraph' && node.textContent === failedPage)
            found.push(Decoration.node(pos, pos + node.nodeSize, { class: 'ec-markdown-page-failed' }));
        if (!node.isText) return;
        const text = node.text ?? '';
        for (let at = text.indexOf(illegible); at >= 0; at = text.indexOf(illegible, at + illegible.length))
            found.push(Decoration.inline(pos + at, pos + at + illegible.length, { class: 'ec-markdown-illegible' }));
    });
    return DecorationSet.create(doc, found);
}

// Draws the illegible places and the pages that were not transcribed.
export function showGaps() {
    return new Plugin<DecorationSet>({
        state: {
            init: (_, state) => gapsIn(state.doc),
            apply: (tr, shown) => (tr.docChanged ? gapsIn(tr.doc) : shown),
        },
        props: {
            decorations(state) {
                return this.getState(state);
            },
        },
    });
}
