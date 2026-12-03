import type { ScanReport } from "../types/report.js";

// Informe de ejemplo para la maqueta mientras no se consume la API (RFC-007).
// Los hallazgos distintos de SCAN001 son ilustrativos: las reglas reales llegan con el RFC-005.
export const sampleReport: ScanReport = {
    schemaVersion: "0.1",
    projectName: "mi-proyecto",
    generatedAt: "2026-11-27T22:00:00+00:00",
    files: [
        { path: "src/App.csproj", type: "dotnet-project" },
        { path: "global.json", type: "dotnet-sdk" },
        { path: "web/package.json", type: "node" },
        { path: "docker-compose.yml", type: "compose" },
    ],
    findings: [
        {
            id: "SCAN001",
            severity: "warning",
            category: "escaneo",
            message: "No se encontraron archivos de configuración compatibles.",
            file: null,
            recommendation: "Verifica que elegiste la carpeta raíz del proyecto.",
        },
        {
            id: "EJEMPLO-ERROR",
            severity: "error",
            category: "versiones",
            message: "El SDK de .NET indicado en global.json no está instalado.",
            file: "global.json",
            recommendation: "Instala la versión del SDK indicada o ajusta global.json.",
        },
        {
            id: "EJEMPLO-INFO",
            severity: "info",
            category: "dependencias",
            message: "El proyecto Node.js no tiene archivo de bloqueo de dependencias.",
            file: "web/package.json",
            recommendation: null,
        },
    ],
};
