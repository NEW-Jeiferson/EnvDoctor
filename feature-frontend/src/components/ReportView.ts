import { SEVERITY_ICONS, type ScanDetail, type Severity } from "../types/report.js";
import { FindingList } from "./FindingList.js";
import { formatDate, h, plural } from "./dom.js";

// Informe de un escaneo: resumen, hallazgos por gravedad y archivos detectados.
export class ReportView {
    private readonly findingList = new FindingList();

    constructor(private readonly container: HTMLElement) {}

    showPlaceholder(message: string): void {
        this.container.replaceChildren(
            h("h2", { attrs: { id: "informe-titulo" }, text: "Informe" }),
            h("p", { className: "empty", text: message }),
        );
    }

    showLoading(): void {
        this.container.setAttribute("aria-busy", "true");
        this.showPlaceholder("Cargando el informe…");
    }

    showError(message: string): void {
        this.container.removeAttribute("aria-busy");
        this.container.replaceChildren(
            h("h2", { attrs: { id: "informe-titulo" }, text: "Informe" }),
            h("p", { className: "alert alert-error", text: message, attrs: { role: "alert" } }),
        );
    }

    render(scan: ScanDetail): void {
        this.container.removeAttribute("aria-busy");
        const counts = countBySeverity(scan);

        this.container.replaceChildren(
            h(
                "div",
                { className: "report-head" },
                h(
                    "div",
                    {},
                    h(
                        "h2",
                        { attrs: { id: "informe-titulo" } },
                        "Informe de ",
                        h("span", { className: "mono", text: scan.projectName }),
                    ),
                    h(
                        "p",
                        { className: "meta" },
                        "Analizado el ",
                        h("time", { text: formatDate(scan.generatedAt), attrs: { datetime: scan.generatedAt } }),
                        " · Recibido el ",
                        h("time", { text: formatDate(scan.receivedAt), attrs: { datetime: scan.receivedAt } }),
                        " · Contrato ",
                        h("span", { className: "mono", text: scan.schemaVersion }),
                    ),
                ),
                h(
                    "ul",
                    { className: "summary", attrs: { "aria-label": "Resumen por gravedad" } },
                    pill("error", plural(counts.error, "error", "errores")),
                    pill("warning", plural(counts.warning, "advertencia", "advertencias")),
                    pill("info", `${counts.info} información`),
                ),
            ),
            h("h3", { text: "Hallazgos" }),
            this.findingList.render(scan.findings),
            h("h3", { text: `Archivos detectados (${scan.files.length})` }),
            renderFiles(scan),
        );
    }
}

function countBySeverity(scan: ScanDetail): Record<Severity, number> {
    const counts: Record<Severity, number> = { error: 0, warning: 0, info: 0 };
    for (const finding of scan.findings) {
        if (finding.severity in counts) {
            counts[finding.severity] += 1;
        }
    }
    return counts;
}

function pill(severity: Severity, label: string): HTMLLIElement {
    return h(
        "li",
        { className: `pill pill-${severity}` },
        h("span", { text: SEVERITY_ICONS[severity], attrs: { "aria-hidden": "true" } }),
        ` ${label}`,
    );
}

function renderFiles(scan: ScanDetail): HTMLElement {
    if (scan.files.length === 0) {
        return h("p", { className: "empty", text: "No se detectaron archivos de configuración compatibles." });
    }
    // tabindex permite desplazar la tabla con el teclado cuando no cabe en pantallas angostas.
    return h(
        "div",
        { className: "table-wrap", attrs: { tabindex: "0", role: "region", "aria-label": "Archivos detectados" } },
        h(
            "table",
            { className: "files" },
            h(
                "thead",
                {},
                h("tr", {}, h("th", { text: "Ruta", attrs: { scope: "col" } }), h("th", { text: "Tipo", attrs: { scope: "col" } })),
            ),
            h(
                "tbody",
                {},
                ...scan.files.map((file) =>
                    h("tr", {}, h("td", { className: "mono", text: file.path }), h("td", { text: file.type })),
                ),
            ),
        ),
    );
}
