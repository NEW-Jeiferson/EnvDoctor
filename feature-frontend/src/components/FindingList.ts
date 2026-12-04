import {
    SEVERITY_GROUP_TITLES,
    SEVERITY_ICONS,
    SEVERITY_LABELS,
    SEVERITY_ORDER,
    type Finding,
    type Severity,
} from "../types/report.js";
import { h } from "./dom.js";

export interface SeverityGroup {
    severity: Severity;
    findings: Finding[];
}

// Agrupa los hallazgos por gravedad en el orden error, warning, info.
// Omite los grupos vacíos y conserva el orden original dentro de cada grupo.
export function groupBySeverity(findings: readonly Finding[]): SeverityGroup[] {
    return SEVERITY_ORDER
        .map((severity) => ({
            severity,
            findings: findings.filter((finding) => finding.severity === severity),
        }))
        .filter((group) => group.findings.length > 0);
}

// Lista de hallazgos agrupada por gravedad. Todo el texto se inserta con textContent.
export class FindingList {
    render(findings: readonly Finding[]): HTMLElement {
        const container = h("div", { className: "finding-list" });
        const groups = groupBySeverity(findings);

        if (groups.length === 0) {
            container.append(h("p", { className: "empty", text: "No se encontraron problemas en este análisis." }));
            return container;
        }

        for (const group of groups) {
            container.append(this.renderGroup(group));
        }
        return container;
    }

    private renderGroup(group: SeverityGroup): HTMLElement {
        const titleId = `grupo-${group.severity}`;
        return h(
            "section",
            { className: "severity-group", attrs: { "aria-labelledby": titleId } },
            h(
                "h4",
                { className: `group-title sev-${group.severity}`, attrs: { id: titleId } },
                h("span", { className: "sev-icon", text: SEVERITY_ICONS[group.severity], attrs: { "aria-hidden": "true" } }),
                ` ${SEVERITY_GROUP_TITLES[group.severity]} `,
                h("span", { className: "count", text: `(${group.findings.length})` }),
            ),
            ...group.findings.map((finding) => this.renderFinding(finding)),
        );
    }

    private renderFinding(finding: Finding): HTMLElement {
        const severity: Severity = SEVERITY_ORDER.includes(finding.severity) ? finding.severity : "info";
        return h(
            "article",
            { className: `finding sev-${severity}` },
            h(
                "header",
                { className: "finding-head" },
                h("span", { className: "sev-label", text: SEVERITY_LABELS[severity] }),
                h("span", { className: "tag mono", text: finding.id }),
                h("span", { className: "tag", text: finding.category }),
            ),
            h("p", { className: "finding-message", text: finding.message }),
            finding.file
                ? h("p", { className: "finding-file" }, "Archivo: ", h("span", { className: "mono", text: finding.file }))
                : h("p", { className: "finding-file muted", text: "Sin archivo asociado" }),
            finding.recommendation
                ? h(
                      "div",
                      { className: "finding-fix" },
                      h("strong", { text: "Cómo resolverlo: " }),
                      h("span", { text: finding.recommendation }),
                  )
                : null,
        );
    }
}
