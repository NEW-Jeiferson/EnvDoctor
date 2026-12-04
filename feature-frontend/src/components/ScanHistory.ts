import { ApiClient, describeError } from "../api/ApiClient.js";
import type { Project, ScanSummary } from "../types/report.js";
import { formatDate, h } from "./dom.js";

export interface ScanHistoryElements {
    filter: HTMLSelectElement;
    list: HTMLUListElement;
    status: HTMLElement;
    more: HTMLButtonElement;
    refresh: HTMLButtonElement;
}

const PAGE_SIZE = 20;

// Historial de informes guardados en la API (GET /api/projects y GET /api/scans).
export class ScanHistory {
    private projects: Project[] = [];
    private items: ScanSummary[] = [];
    private page = 1;
    private total = 0;
    private selectedId: string | null = null;

    constructor(
        private readonly api: ApiClient,
        private readonly els: ScanHistoryElements,
        private readonly onSelect: (scanId: string) => void,
    ) {
        els.filter.addEventListener("change", () => void this.reloadScans());
        els.refresh.addEventListener("click", () => void this.reload());
        els.more.addEventListener("click", () => void this.loadNextPage());
    }

    get firstScanId(): string | null {
        return this.items[0]?.id ?? null;
    }

    // Busca el proyecto por nombre; si no está, vuelve a pedir la lista (puede ser un informe nuevo).
    async findProject(name: string): Promise<Project | undefined> {
        const known = this.projects.find((project) => project.name === name);
        if (known) {
            return known;
        }
        this.projects = await this.api.listProjects();
        return this.projects.find((project) => project.name === name);
    }

    setSelected(scanId: string | null): void {
        this.selectedId = scanId;
        for (const button of this.els.list.querySelectorAll<HTMLButtonElement>("button[data-scan-id]")) {
            const current = button.dataset.scanId === scanId;
            button.classList.toggle("is-current", current);
            if (current) {
                button.setAttribute("aria-current", "true");
            } else {
                button.removeAttribute("aria-current");
            }
        }
    }

    // Carga proyectos y la primera página de informes.
    async reload(): Promise<void> {
        this.setStatus("Cargando el historial…");
        try {
            this.projects = await this.api.listProjects();
            this.renderFilter();
            await this.reloadScans();
        } catch (error) {
            this.items = [];
            this.total = 0;
            this.renderList();
            this.setStatus(describeError(error, this.api.baseUrl), true);
        }
    }

    private async reloadScans(): Promise<void> {
        this.page = 1;
        this.items = [];
        this.total = 0;
        this.setStatus("Cargando el historial…");
        try {
            const result = await this.api.listScans({ project: this.els.filter.value || undefined, page: 1, pageSize: PAGE_SIZE });
            this.items = result.items;
            this.total = result.total;
            this.renderList();
        } catch (error) {
            this.renderList();
            this.setStatus(describeError(error, this.api.baseUrl), true);
        }
    }

    private async loadNextPage(): Promise<void> {
        this.els.more.disabled = true;
        try {
            const result = await this.api.listScans({
                project: this.els.filter.value || undefined,
                page: this.page + 1,
                pageSize: PAGE_SIZE,
            });
            this.page = result.page;
            this.total = result.total;
            this.items = this.items.concat(result.items);
            this.renderList();
        } catch (error) {
            this.setStatus(describeError(error, this.api.baseUrl), true);
        } finally {
            this.els.more.disabled = false;
        }
    }

    private renderFilter(): void {
        const previous = this.els.filter.value;
        const options = [h("option", { text: "Todos los proyectos", attrs: { value: "" } })];
        for (const project of [...this.projects].sort((a, b) => a.name.localeCompare(b.name, "es"))) {
            options.push(h("option", { text: `${project.name} (${project.scanCount})`, attrs: { value: project.name } }));
        }
        this.els.filter.replaceChildren(...options);
        this.els.filter.value = this.projects.some((p) => p.name === previous) ? previous : "";
    }

    private renderList(): void {
        this.els.list.replaceChildren(...this.items.map((scan) => this.renderItem(scan)));
        this.els.more.hidden = this.items.length >= this.total;

        if (this.items.length === 0) {
            this.setStatus("Aún no hay informes guardados. Analiza un proyecto con el CLI y envía el informe a la API.");
        } else {
            this.setStatus(`Mostrando ${this.items.length} de ${this.total} informes.`);
        }
        this.setSelected(this.selectedId);
    }

    private renderItem(scan: ScanSummary): HTMLLIElement {
        const button = h(
            "button",
            { className: "history-item", attrs: { type: "button", "data-scan-id": scan.id } },
            h("span", { className: "mono history-name", text: scan.projectName }),
            h("span", { className: "meta", text: formatDate(scan.generatedAt) }),
            h(
                "span",
                { className: "history-counts" },
                h("span", { className: "count-error", text: `${scan.errorCount} err.` }),
                " · ",
                h("span", { className: "count-warning", text: `${scan.warningCount} adv.` }),
                " · ",
                h("span", { className: "count-info", text: `${scan.infoCount} info` }),
                ` · ${scan.fileCount} arch.`,
            ),
        );
        button.addEventListener("click", () => this.onSelect(scan.id));
        return h("li", {}, button);
    }

    private setStatus(message: string, isError = false): void {
        this.els.status.textContent = message;
        this.els.status.classList.toggle("alert", isError);
        this.els.status.classList.toggle("alert-error", isError);
    }
}
