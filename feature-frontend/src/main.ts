import { ApiClient, describeError, resolveApiBaseUrl } from "./api/ApiClient.js";
import { ChatPanel } from "./components/ChatPanel.js";
import { ConsentDialog } from "./components/ConsentDialog.js";
import { ReportView } from "./components/ReportView.js";
import { ScanHistory } from "./components/ScanHistory.js";
import { byId } from "./components/dom.js";

// Punto de entrada: conecta el historial, el informe, el consentimiento y el chat.
const api = new ApiClient(resolveApiBaseUrl());
byId("api-url", HTMLElement).textContent = api.baseUrl;

const report = new ReportView(byId("informe", HTMLElement));

const chat = new ChatPanel(
    api,
    {
        messages: byId("chat-messages", HTMLOListElement),
        form: byId("chat-form", HTMLFormElement),
        question: byId("chat-question", HTMLTextAreaElement),
        counter: byId("chat-counter", HTMLElement),
        send: byId("chat-send", HTMLButtonElement),
        notice: byId("chat-notice", HTMLElement),
    },
    () => void consent.refresh(),
);

const consent = new ConsentDialog(
    api,
    {
        status: byId("consent-status", HTMLElement),
        error: byId("consent-error", HTMLElement),
        openButton: byId("consent-open", HTMLButtonElement),
        revokeButton: byId("consent-revoke", HTMLButtonElement),
        dialog: byId("consent-dialog", HTMLDialogElement),
        checkbox: byId("consent-check", HTMLInputElement),
        acceptButton: byId("consent-accept", HTMLButtonElement),
        cancelButton: byId("consent-cancel", HTMLButtonElement),
    },
    (current) => chat.setConsent(current?.granted === true),
);

const history = new ScanHistory(
    api,
    {
        filter: byId("history-filter", HTMLSelectElement),
        list: byId("history-list", HTMLUListElement),
        status: byId("history-status", HTMLElement),
        more: byId("history-more", HTMLButtonElement),
        refresh: byId("history-refresh", HTMLButtonElement),
    },
    (scanId) => void openScan(scanId),
);

// Evita que una respuesta lenta de un informe anterior reemplace al que se abrió después.
let openRequest = 0;

async function openScan(scanId: string): Promise<void> {
    const request = ++openRequest;
    history.setSelected(scanId);
    rememberScanInUrl(scanId);
    report.showLoading();
    chat.setScan(null);

    try {
        const scan = await api.getScan(scanId);
        if (request !== openRequest) {
            return;
        }
        report.render(scan);
        chat.setScan(scan);
        const project = await history.findProject(scan.projectName);
        if (request === openRequest) {
            await consent.load(project?.id ?? null);
        }
    } catch (error) {
        if (request !== openRequest) {
            return;
        }
        report.showError(describeError(error, api.baseUrl));
        await consent.load(null);
    }
}

// El id del informe abierto se guarda en la dirección (?scan=...) para poder recargar la página.
// No es un dato sensible; no se usa localStorage.
function rememberScanInUrl(scanId: string): void {
    const url = new URL(window.location.href);
    url.searchParams.set("scan", scanId);
    window.history.replaceState(null, "", url);
}

async function start(): Promise<void> {
    report.showPlaceholder("Cargando…");
    await history.reload();
    const fromUrl = new URL(window.location.href).searchParams.get("scan");
    const scanId = fromUrl || history.firstScanId;
    if (scanId) {
        await openScan(scanId);
    } else {
        report.showPlaceholder("Aún no hay informes. Analiza un proyecto con el CLI y envía el informe a la API (ver el manual de usuario).");
    }
}

void start();
