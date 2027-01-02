// The transcript of a file: a Markdown text with a marker on the line before each page, which shows as a separator and
// is written back as it was. What the transcript says is missing is drawn apart.
import { $node, $remark } from '@milkdown/kit/utils';
import { Plugin } from '@milkdown/kit/prose/state';
import { canSplit } from '@milkdown/kit/prose/transform';
import { remarkStringifyOptionsCtx } from '@milkdown/kit/core';
import { Decoration, DecorationSet } from '@milkdown/kit/prose/view';
import { required } from '../../js/required.js';
import type { Ctx, MilkdownPlugin } from '@milkdown/kit/ctx';
import type { NodeSchema } from '@milkdown/kit/transformer';
import type { Node as ProseNode } from '@milkdown/kit/prose/model';
import type { Transaction } from '@milkdown/kit/prose/state';
import type { EditorView, NodeView } from '@milkdown/kit/prose/view';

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

// A note in brackets as Markdown escapes it, unless the brackets alone would read as a link, a footnote or a task.
const escapedNote = /\\\[(?![ xX]\]|\^)((?:\\.|[^[\]\\\n])*\])(?![:([])/g;

// The text is written with its notes in brackets, [nečitelné] among them, as they stand.
export function writeNotes(ctx: Ctx) {
    ctx.update(remarkStringifyOptionsCtx, (options) => {
        const write = required(options.handlers?.text);
        return {
            ...options,
            handlers: {
                ...options.handlers,
                text: (node, parent, state, info) => {
                    const text = write(node, parent, state, info);
                    // What follows the text counts too.
                    return (text + info.after)
                        .replace(escapedNote, '[$1')
                        .slice(0, info.after ? -info.after.length : undefined);
                },
            },
        };
    });
}

interface PagePlace {
    page: number;
    pos: number;
    top: boolean;
}

function pagesIn(doc: ProseNode) {
    const found: PagePlace[] = [];
    doc.descendants((node, pos, parent) => {
        if (node.type.name === 'page_marker') found.push({ page: node.attrs.page as number, pos, top: parent === doc });
        return !node.isTextblock;
    });
    return found;
}

// Puts separators at pos of the document of tr, always between its outermost blocks: at the edge of a block next to it,
// elsewhere the block splits.
function insertPages(tr: Transaction, pos: number, markers: ProseNode[]) {
    let $pos = tr.doc.resolve(pos);
    while ($pos.depth > 0) {
        if ($pos.parentOffset === 0) $pos = tr.doc.resolve($pos.before());
        else if ($pos.parentOffset === $pos.parent.content.size) $pos = tr.doc.resolve($pos.after());
        else break;
    }
    const { depth } = $pos;
    if (depth === 0) tr.insert($pos.pos, markers);
    else if (canSplit(tr.doc, $pos.pos, depth)) tr.split($pos.pos, depth).insert($pos.pos + depth, markers);
    else tr.insert($pos.after(1), markers);
}

// A page without a block of its own gets an empty paragraph, so the cursor can stand on it.
function makeRoom(tr: Transaction) {
    const places: number[] = [];
    tr.doc.forEach((node, pos, index) => {
        if (node.type.name !== 'page_marker') return;
        const next = tr.doc.maybeChild(index + 1);
        if (!next || next.type === node.type) places.push(pos + node.nodeSize);
    });
    for (const pos of places.reverse()) tr.insert(pos, tr.doc.type.schema.nodes.paragraph.create());
}

// Readies the separators of the document in view for an edit.
export function openPages(view: EditorView) {
    const { tr } = view.state;
    makeRoom(tr);
    if (tr.docChanged) view.dispatch(tr.setMeta('addToHistory', false));
}

// While editable() the separators stay as they were: one that a change removes comes back where it stood, one that it
// adds goes and one that it puts inside another block, as a quote does, splits the block, all in the same step.
export function keepPages(editable: () => boolean) {
    return new Plugin({
        appendTransaction(transactions, before, after) {
            if (!editable() || !transactions.some((tr) => tr.docChanged)) return null;
            const was = pagesIn(before.doc);
            const now = pagesIn(after.doc);
            const { tr } = after;
            if (was.length !== now.length || now.some(({ page, top }, index) => !top || page !== was[index].page)) {
                const top = new Set(now.filter((place) => place.top).map(({ pos }) => pos));
                const kept = new Set<number>();
                const lost = new Map<number, ProseNode[]>();
                for (const { pos } of was) {
                    let at = pos;
                    let gone = false;
                    for (const { mapping } of transactions) {
                        gone ||= mapping.mapResult(at, 1).deletedAfter;
                        at = mapping.map(at, gone ? -1 : 1);
                    }
                    if (gone || !top.has(at)) lost.set(at, [...(lost.get(at) ?? []), required(before.doc.nodeAt(pos))]);
                    else kept.add(at);
                }
                const added = now.filter(({ pos }) => !kept.has(pos)).map(({ pos }) => pos);
                // From the end, so that no step moves the place of the next.
                for (const pos of [...new Set([...added, ...lost.keys()])].sort((a, b) => b - a)) {
                    if (added.includes(pos)) tr.delete(pos, pos + 1);
                    const markers = lost.get(pos);
                    if (markers) insertPages(tr, pos, markers);
                }
            }
            makeRoom(tr);
            return tr.docChanged ? tr : null;
        },
    });
}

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
