import type {
    AssistantAnswer,
    Consent,
    ProblemDetails,
    Project,
    ScanDetail,
    ScanPage,
} from "../types/report.js";

// Error de una llamada a la API. status 0 significa que no hubo respuesta
// (API detenida, sin red o bloqueada por CORS).
export class ApiError extends Error {
    constructor(
        readonly status: number,
        readonly problem: ProblemDetails | null,
    ) {
        super(problem?.title ?? `Error ${status}`);
        this.name = "ApiError";
    }
}

export interface ScanQuery {
    project?: string;
    page?: number;
    pageSize?: number;
}

export const QUESTION_MIN_LENGTH = 3;
export const QUESTION_MAX_LENGTH = 1000;

// URL base de la API. Por defecto, el mismo host de la página en el puerto 5080
// (http://127.0.0.1:8080 -> http://127.0.0.1:5080), que son los orígenes permitidos por CORS.
// Se puede cambiar con <meta name="envdoctor-api" content="http://host:puerto">.
export function resolveApiBaseUrl(): string {
    const meta = document.querySelector<HTMLMetaElement>('meta[name="envdoctor-api"]');
    const configured = meta?.content.trim();
    if (configured) {
        return configured.replace(/\/+$/, "");
    }
    const host = window.location.hostname || "127.0.0.1";
    return `http://${host}:5080`;
}

export class ApiClient {
    constructor(readonly baseUrl: string) {}

    listProjects(): Promise<Project[]> {
        return this.request<Project[]>("GET", "/api/projects");
    }

    listScans(query: ScanQuery = {}): Promise<ScanPage> {
        const params = new URLSearchParams();
        if (query.project) {
            params.set("project", query.project);
        }
        params.set("page", String(query.page ?? 1));
        params.set("pageSize", String(query.pageSize ?? 20));
        return this.request<ScanPage>("GET", `/api/scans?${params.toString()}`);
    }

    getScan(id: string): Promise<ScanDetail> {
        return this.request<ScanDetail>("GET", `/api/scans/${encodeURIComponent(id)}`);
    }

    getConsent(projectId: string): Promise<Consent> {
        return this.request<Consent>("GET", this.consentPath(projectId));
    }

    grantConsent(projectId: string): Promise<Consent> {
        return this.request<Consent>("PUT", this.consentPath(projectId));
    }

    revokeConsent(projectId: string): Promise<Consent> {
        return this.request<Consent>("DELETE", this.consentPath(projectId));
    }

    askAssistant(scanId: string, question: string): Promise<AssistantAnswer> {
        return this.request<AssistantAnswer>(
            "POST",
            `/api/scans/${encodeURIComponent(scanId)}/assistant`,
            { question },
        );
    }

    private consentPath(projectId: string): string {
        return `/api/projects/${encodeURIComponent(projectId)}/consent`;
    }

    private async request<T>(method: string, path: string, body?: unknown): Promise<T> {
        const init: RequestInit = { method, headers: { Accept: "application/json" } };
        if (body !== undefined) {
            init.headers = { Accept: "application/json", "Content-Type": "application/json" };
            init.body = JSON.stringify(body);
        }

        let response: Response;
        try {
            response = await fetch(`${this.baseUrl}${path}`, init);
        } catch {
            throw new ApiError(0, null);
        }

        if (!response.ok) {
            throw new ApiError(response.status, await readProblem(response));
        }
        return (await response.json()) as T;
    }
}

async function readProblem(response: Response): Promise<ProblemDetails | null> {
    try {
        const data: unknown = await response.json();
        return typeof data === "object" && data !== null ? (data as ProblemDetails) : null;
    } catch {
        return null;
    }
}

// Mensaje para el usuario según el código de error.
// Los textos de la API (title, detail) no se muestran tal cual porque pueden venir en inglés
// o con detalles técnicos; solo se usan los de validación (400) cuando existen.
export function describeError(error: unknown, baseUrl: string): string {
    if (!(error instanceof ApiError)) {
        return "Ocurrió un error inesperado en la página. Recarga e inténtalo de nuevo.";
    }
    switch (error.status) {
        case 0:
            return `No se pudo conectar con la API en ${baseUrl}. Comprueba que esté iniciada (docker compose up) y vuelve a intentarlo.`;
        case 400:
            return validationMessage(error.problem) ?? "La API rechazó la petición por datos no válidos.";
        case 403:
            return "Este proyecto no tiene consentimiento vigente para usar el asistente de IA local. Revisa y acepta el consentimiento para continuar.";
        case 404:
            return "No se encontró lo que buscabas. Puede que el informe o el proyecto ya no exista; actualiza el historial.";
        case 413:
            return "La petición es demasiado grande para la API (máximo 1 MB).";
        case 429:
            // Código reservado por la API (RFC-009): Ollama no tiene cuota de uso.
            return "La IA local rechazó la consulta. Inténtalo de nuevo.";
        case 502:
            // RFC-009: Ollama apagado o inalcanzable, modelo sin descargar, respuesta cortada o tiempo agotado.
            return "La IA local no respondió. Puede que Ollama esté apagado, que el modelo aún no esté descargado o que tardara demasiado. Inténtalo de nuevo.";
        case 503:
            // RFC-009: el proveedor configurado no es ollama o falta la dirección de Ollama.
            return "La IA local no está disponible: la API no tiene configurado el asistente (proveedor o dirección de Ollama). Revisa el Docker Compose.";
        default:
            if (error.status >= 500) {
                return `La API tuvo un error interno (${error.status}). Inténtalo de nuevo más tarde.`;
            }
            return `La API respondió con el error ${error.status}.`;
    }
}

function validationMessage(problem: ProblemDetails | null): string | null {
    if (!problem?.errors) {
        return null;
    }
    const messages = Object.values(problem.errors).flat().filter((m) => typeof m === "string");
    return messages.length > 0 ? messages.join(" ") : null;
}
