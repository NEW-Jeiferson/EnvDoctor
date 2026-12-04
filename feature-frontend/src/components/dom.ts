// Utilidades para construir la interfaz sin innerHTML.
// Todo texto se agrega con textContent o como nodo de texto, así el contenido
// que viene del informe o de la IA nunca se interpreta como HTML (evita XSS).

export type Child = Node | string | number | null | undefined | false;

export interface ElementProps {
    className?: string;
    text?: string;
    attrs?: Record<string, string>;
}

export function h<K extends keyof HTMLElementTagNameMap>(
    tag: K,
    props: ElementProps = {},
    ...children: Child[]
): HTMLElementTagNameMap[K] {
    const node = document.createElement(tag);
    if (props.className) {
        node.className = props.className;
    }
    if (props.text !== undefined) {
        node.textContent = props.text;
    }
    if (props.attrs) {
        for (const [name, value] of Object.entries(props.attrs)) {
            node.setAttribute(name, value);
        }
    }
    for (const child of children) {
        if (child === null || child === undefined || child === false) {
            continue;
        }
        node.append(child instanceof Node ? child : document.createTextNode(String(child)));
    }
    return node;
}

// Busca un elemento que la página debe tener; si falta, falla con un mensaje claro.
export function byId<T extends HTMLElement>(id: string, type: { new (): T }): T {
    const node = document.getElementById(id);
    if (!(node instanceof type)) {
        throw new Error(`Falta el elemento #${id} en index.html.`);
    }
    return node;
}

const dateFormat = new Intl.DateTimeFormat("es", { dateStyle: "medium", timeStyle: "short" });

// Fecha ISO 8601 en la hora local del usuario; si no se puede leer, se muestra tal cual.
export function formatDate(iso: string | null | undefined): string {
    if (!iso) {
        return "—";
    }
    const date = new Date(iso);
    return Number.isNaN(date.getTime()) ? iso : dateFormat.format(date);
}

export function plural(count: number, singular: string, pluralForm: string): string {
    return `${count} ${count === 1 ? singular : pluralForm}`;
}
