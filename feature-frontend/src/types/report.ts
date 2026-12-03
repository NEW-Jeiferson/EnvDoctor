// Tipos del contrato del informe 0.1 (docs/03-contrato-informe.md).
// Cambiar el contrato exige un RFC y subir schemaVersion.

export type Severity = "info" | "warning" | "error";

export type FileType =
    | "dotnet-project"
    | "dotnet-solution"
    | "dotnet-sdk"
    | "node"
    | "node-lock"
    | "python"
    | "dockerfile"
    | "compose";

export interface ScannedFile {
    path: string;
    type: FileType;
}

export interface Finding {
    id: string;
    severity: Severity;
    category: string;
    message: string;
    file?: string | null;
    recommendation?: string | null;
}

export interface ScanReport {
    schemaVersion: string;
    projectName: string;
    generatedAt: string;
    files: ScannedFile[];
    findings: Finding[];
}

// Orden en que se muestran los grupos: lo más grave primero.
export const SEVERITY_ORDER: readonly Severity[] = ["error", "warning", "info"];

// Etiquetas en texto: la gravedad no debe depender solo del color.
export const SEVERITY_LABELS: Readonly<Record<Severity, string>> = {
    error: "Error",
    warning: "Advertencia",
    info: "Información",
};
