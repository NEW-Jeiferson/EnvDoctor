// Tipos del contrato del informe 0.1 (docs/03-contrato-informe.md)
// y de las respuestas de la API (feature-backend/docs/04-api.md).
// Cambiar el contrato exige un RFC y subir schemaVersion.

export type Severity = "info" | "warning" | "error";

export interface ScannedFile {
    path: string;
    // dotnet-project, dotnet-solution, dotnet-sdk, node, node-lock, python, dockerfile o compose.
    // Se deja como texto para mostrar también tipos que agregue una versión futura del contrato.
    type: string;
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

// GET /api/scans/{id}: el informe más su id y la fecha en que la API lo recibió.
export interface ScanDetail extends ScanReport {
    id: string;
    receivedAt: string;
}

// Elemento de GET /api/scans.
export interface ScanSummary {
    id: string;
    projectName: string;
    schemaVersion: string;
    generatedAt: string;
    receivedAt: string;
    fileCount: number;
    errorCount: number;
    warningCount: number;
    infoCount: number;
}

export interface ScanPage {
    items: ScanSummary[];
    page: number;
    pageSize: number;
    total: number;
}

export interface Project {
    id: string;
    name: string;
    createdAt: string;
    lastScanAt: string | null;
    scanCount: number;
}

export interface Consent {
    projectId: string;
    granted: boolean;
    provider: string | null;
    currentProvider: string;
    grantedAt: string | null;
    revokedAt: string | null;
}

export interface Citation {
    findingId: string;
    file: string | null;
}

export interface AssistantAnswer {
    answer: string;
    citations: Citation[];
    discardedCitations: number;
}

// Errores de la API (RFC 9457).
export interface ProblemDetails {
    type?: string;
    title?: string;
    status?: number;
    detail?: string;
    errors?: Record<string, string[]>;
}

// Orden en que se muestran los grupos: lo más grave primero.
export const SEVERITY_ORDER: readonly Severity[] = ["error", "warning", "info"];

// Etiquetas en texto: la gravedad no debe depender solo del color.
export const SEVERITY_LABELS: Readonly<Record<Severity, string>> = {
    error: "Error",
    warning: "Advertencia",
    info: "Información",
};

export const SEVERITY_GROUP_TITLES: Readonly<Record<Severity, string>> = {
    error: "Errores",
    warning: "Advertencias",
    info: "Información",
};

export const SEVERITY_ICONS: Readonly<Record<Severity, string>> = {
    error: "✖",
    warning: "▲",
    info: "i",
};
