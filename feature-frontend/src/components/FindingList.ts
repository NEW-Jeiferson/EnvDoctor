import { SEVERITY_ORDER, type Finding, type Severity } from "../types/report.js";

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

// La representación en pantalla se implementa en el RFC-007.
// Regla: el contenido del informe se inserta con textContent, nunca con innerHTML.
export class FindingList {
}
