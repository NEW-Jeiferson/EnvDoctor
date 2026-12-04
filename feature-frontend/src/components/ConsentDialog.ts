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
        this.els.checkbox.checked = false;
        this.els.acceptButton.disabled = true;
        this.els.dialog.showModal();
    }

    private async accept(): Promise<void> {
        if (!this.projectId || !this.els.checkbox.checked) {
            return;
        }
        this.els.acceptButton.disabled = true;
        try {
            this.consent = await this.api.grantConsent(this.projectId);
            this.setError(null);
            this.els.dialog.close();
        } catch (error) {
            this.els.dialog.close();
            this.setError(describeError(error, this.api.baseUrl));
        }
        this.render();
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
        this.onChange(this.consent);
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
            status.textContent = `Consentimiento vigente para ${this.consent.provider ?? this.consent.currentProvider} desde el ${formatDate(this.consent.grantedAt)}.`;
        } else {
            status.classList.add("consent-off");
            const previous = this.consent.provider && this.consent.provider !== this.consent.currentProvider
                ? ` El consentimiento anterior era para ${this.consent.provider}; el proveedor cambió y hay que volver a aceptarlo.`
                : "";
            status.textContent = `Sin consentimiento: no se enviará nada al proveedor de IA (${this.consent.currentProvider}).${previous}`;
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
