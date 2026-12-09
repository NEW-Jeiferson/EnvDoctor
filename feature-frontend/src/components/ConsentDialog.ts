import { ApiClient, describeError } from "../api/ApiClient.js";
import type { Consent } from "../types/report.js";
import { formatDate } from "./dom.js";

export interface ConsentElements {
    status: HTMLElement;
    error: HTMLElement;
    openButton: HTMLButtonElement;
    revokeButton: HTMLButtonElement;
    dialog: HTMLDialogElement;
    checkbox: HTMLInputElement;
    acceptButton: HTMLButtonElement;
    cancelButton: HTMLButtonElement;
}

// Consentimiento por proyecto para enviar datos al proveedor de IA
// (GET, PUT y DELETE /api/projects/{id}/consent).
// El usuario solo puede aceptar después de leer el aviso y marcar la casilla.
export class ConsentDialog {
    private projectId: string | null = null;
    private consent: Consent | null = null;
    private loadRequest = 0;
    private returnFocus: HTMLElement | null = null;

    constructor(
        private readonly api: ApiClient,
        private readonly els: ConsentElements,
        private readonly onChange: (consent: Consent | null) => void,
    ) {
        els.openButton.addEventListener("click", () => this.open());
        els.revokeButton.addEventListener("click", () => void this.revoke());
        els.checkbox.addEventListener("change", () => {
            els.acceptButton.disabled = !els.checkbox.checked;
        });
        els.acceptButton.addEventListener("click", () => void this.accept());
        els.cancelButton.addEventListener("click", () => els.dialog.close());
        // Esc cierra el diálogo de forma nativa (evento cancel) y también pasa por aquí.
        els.dialog.addEventListener("close", () => {
            this.restoreFocus(this.returnFocus);
            this.returnFocus = null;
        });
        this.render();
    }

    get granted(): boolean {
        return this.consent?.granted === true;
    }

    async load(projectId: string | null): Promise<void> {
        const request = ++this.loadRequest;
        this.projectId = projectId;
        this.consent = null;
        this.setError(null);
        this.render();
        if (!projectId) {
            this.onChange(null);
            return;
        }
        let consent: Consent | null = null;
        let failure: unknown = null;
        try {
            consent = await this.api.getConsent(projectId);
        } catch (error) {
            failure = error;
        }
        if (request !== this.loadRequest) {
            return; // Ya se pidió el consentimiento de otro proyecto.
        }
        this.consent = consent;
        if (failure !== null) {
            this.setError(describeError(failure, this.api.baseUrl));
        }
        this.render();
        this.onChange(this.consent);
    }

    refresh(): Promise<void> {
        return this.load(this.projectId);
    }

    open(): void {
        if (!this.projectId) {
            return;
        }
        this.returnFocus = document.activeElement instanceof HTMLElement ? document.activeElement : null;
        this.els.checkbox.checked = false;
        this.els.acceptButton.disabled = true;
        this.els.dialog.showModal();
        this.els.checkbox.focus();
    }

    private async accept(): Promise<void> {
        if (!this.projectId || !this.els.checkbox.checked) {
            return;
        }
        this.els.acceptButton.disabled = true;
        try {
            this.consent = await this.api.grantConsent(this.projectId);
            this.setError(null);
        } catch (error) {
            this.setError(describeError(error, this.api.baseUrl));
        }
        // Primero se actualizan los botones y luego se cierra, para devolver el foco a uno visible.
        this.render();
        this.els.dialog.close();
        this.onChange(this.consent);
    }

    private async revoke(): Promise<void> {
        if (!this.projectId) {
            return;
        }
        this.els.revokeButton.disabled = true;
        try {
            this.consent = await this.api.revokeConsent(this.projectId);
            this.setError(null);
        } catch (error) {
            this.setError(describeError(error, this.api.baseUrl));
        }
        this.render();
        this.restoreFocus(this.els.openButton);
        this.onChange(this.consent);
    }

    // Al cerrar el diálogo (Aceptar, Cancelar o Esc) el foco vuelve al botón que lo abrió,
    // o al primer botón visible si ese desapareció.
    private restoreFocus(preferred: HTMLElement | null): void {
        const candidates = [preferred, this.els.openButton, this.els.revokeButton];
        const target = candidates.find(
            (node): node is HTMLElement =>
                node !== null && node.isConnected && !node.hidden && !(node instanceof HTMLButtonElement && node.disabled),
        );
        target?.focus();
    }

    private render(): void {
        const { status, openButton, revokeButton } = this.els;
        status.classList.remove("consent-on", "consent-off");

        if (!this.projectId) {
            status.textContent = "Selecciona un informe para ver el consentimiento de su proyecto.";
            openButton.hidden = true;
            revokeButton.hidden = true;
            return;
        }
        if (!this.consent) {
            status.textContent = "Consultando el consentimiento…";
            openButton.hidden = true;
            revokeButton.hidden = true;
            return;
        }

        if (this.consent.granted) {
            status.classList.add("consent-on");
            status.textContent = `Consentimiento vigente para ${providerLabel(this.consent.provider ?? this.consent.currentProvider)} desde el ${formatDate(this.consent.grantedAt)}.`;
        } else {
            status.classList.add("consent-off");
            // Los consentimientos de la Fase 2 eran para gemini y no valen para ollama (RFC-009).
            const previous = this.consent.provider && this.consent.provider !== this.consent.currentProvider
                ? ` El consentimiento anterior era para ${providerLabel(this.consent.provider)}; ahora el asistente usa ${providerLabel(this.consent.currentProvider)} y hay que volver a aceptarlo.`
                : "";
            status.textContent = `Sin consentimiento: el asistente (${providerLabel(this.consent.currentProvider)}) no recibirá datos de este proyecto.${previous}`;
        }
        openButton.hidden = this.consent.granted;
        openButton.disabled = false;
        revokeButton.hidden = !this.consent.granted;
        revokeButton.disabled = false;
    }

    private setError(message: string | null): void {
        this.els.error.textContent = message ?? "";
        this.els.error.hidden = message === null;
    }
}

function providerLabel(provider: string): string {
    switch (provider) {
        case "ollama":
            return "la IA local (Ollama)";
        case "gemini":
            return "Gemini";
        default:
            return provider;
    }
}
