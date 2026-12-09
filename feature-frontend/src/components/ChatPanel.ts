import {
    ApiClient,
    ApiError,
    QUESTION_MAX_LENGTH,
    QUESTION_MIN_LENGTH,
    describeError,
} from "../api/ApiClient.js";
import type { AssistantAnswer, ScanDetail } from "../types/report.js";
import { h, plural } from "./dom.js";

export interface ChatElements {
    messages: HTMLOListElement;
    form: HTMLFormElement;
    question: HTMLTextAreaElement;
    counter: HTMLElement;
    send: HTMLButtonElement;
    notice: HTMLElement;
}

// Chat con el asistente de IA sobre el informe abierto (POST /api/scans/{id}/assistant).
// La conversación vive solo en memoria: no se guarda en localStorage.
export class ChatPanel {
    private scan: ScanDetail | null = null;
    private consentGranted = false;
    private pending = false;

    constructor(
        private readonly api: ApiClient,
        private readonly els: ChatElements,
        private readonly onConsentMissing: () => void,
    ) {
        els.question.maxLength = QUESTION_MAX_LENGTH;
        els.question.addEventListener("input", () => this.updateControls());
        els.form.addEventListener("submit", (event) => {
            event.preventDefault();
            void this.send();
        });
        this.updateControls();
    }

    setScan(scan: ScanDetail | null): void {
        if (scan?.id !== this.scan?.id) {
            this.els.messages.replaceChildren();
        }
        this.scan = scan;
        this.updateControls();
    }

    setConsent(granted: boolean): void {
        this.consentGranted = granted;
        this.updateControls();
    }

    private async send(): Promise<void> {
        const question = this.els.question.value.trim();
        if (!this.scan || this.pending || !this.isValid(question)) {
            return;
        }
        const scanId = this.scan.id;

        this.pending = true;
        this.els.messages.append(h("li", { className: "msg msg-user", text: question }));

        // El modelo local corre en CPU y puede tardar más de un minuto: se muestra el tiempo
        // transcurrido. El contador está oculto para lectores de pantalla para no anunciarlo cada segundo.
        const elapsed = h("span", { className: "elapsed", text: "0 s", attrs: { "aria-hidden": "true" } });
        const waiting = h(
            "li",
            { className: "msg msg-ai msg-pending" },
            h("span", { className: "spinner", attrs: { "aria-hidden": "true" } }),
            h("span", { text: "El modelo local está pensando, puede tardar… " }),
            elapsed,
        );
        const startedAt = Date.now();
        const timer = window.setInterval(() => {
            elapsed.textContent = `${Math.round((Date.now() - startedAt) / 1000)} s`;
        }, 1000);

        this.els.messages.setAttribute("aria-busy", "true");
        this.els.messages.append(waiting);
        waiting.scrollIntoView({ block: "nearest" });
        this.els.question.value = "";
        this.updateControls();

        try {
            const answer = await this.api.askAssistant(scanId, question);
            waiting.replaceWith(this.renderAnswer(answer));
        } catch (error) {
            waiting.replaceWith(
                h("li", { className: "msg msg-error", text: describeError(error, this.api.baseUrl), attrs: { role: "alert" } }),
            );
            if (error instanceof ApiError && error.status === 403) {
                this.onConsentMissing();
            }
        } finally {
            window.clearInterval(timer);
            this.els.messages.removeAttribute("aria-busy");
            this.pending = false;
            this.updateControls();
            this.els.messages.lastElementChild?.scrollIntoView({ block: "nearest" });
        }
    }

    private renderAnswer(answer: AssistantAnswer): HTMLLIElement {
        const citations = answer.citations.length > 0
            ? h(
                  "div",
                  { className: "cite" },
                  h("span", { text: "Basado en: " }),
                  h(
                      "ul",
                      { className: "cite-list" },
                      ...answer.citations.map((citation) =>
                          h(
                              "li",
                              {},
                              h("span", { className: "mono", text: citation.findingId }),
                              citation.file ? " · " : null,
                              citation.file ? h("span", { className: "mono", text: citation.file }) : null,
                          ),
                      ),
                  ),
              )
            : h("p", { className: "cite", text: "La respuesta no cita ningún hallazgo del informe." });

        const discarded = answer.discardedCitations > 0
            ? h("p", {
                  className: "cite",
                  text: `Se descartaron ${plural(answer.discardedCitations, "cita", "citas")} que no correspondían a este informe.`,
              })
            : null;

        return h("li", { className: "msg msg-ai" }, h("p", { className: "answer", text: answer.answer }), citations, discarded);
    }

    private isValid(question: string): boolean {
        return question.length >= QUESTION_MIN_LENGTH && question.length <= QUESTION_MAX_LENGTH;
    }

    private updateControls(): void {
        const length = this.els.question.value.trim().length;
        const enabled = this.scan !== null && this.consentGranted && !this.pending;

        this.els.question.disabled = !enabled;
        this.els.send.disabled = !enabled || !this.isValid(this.els.question.value.trim());
        this.els.send.textContent = this.pending ? "Esperando…" : "Enviar";
        this.els.counter.textContent = `${length} / ${QUESTION_MAX_LENGTH}`;
        this.els.counter.classList.toggle("over", length > 0 && length < QUESTION_MIN_LENGTH);

        if (this.pending) {
            this.els.notice.textContent = "Esperando la respuesta del modelo local. En un equipo sin tarjeta gráfica puede tardar más de un minuto.";
        } else if (!this.scan) {
            this.els.notice.textContent = "Abre un informe para preguntar al asistente.";
        } else if (!this.consentGranted) {
            this.els.notice.textContent = "Para usar el asistente, primero acepta el consentimiento de este proyecto.";
        } else if (length > 0 && length < QUESTION_MIN_LENGTH) {
            this.els.notice.textContent = `La pregunta debe tener al menos ${QUESTION_MIN_LENGTH} caracteres.`;
        } else {
            this.els.notice.textContent = "Las respuestas citan los hallazgos del informe en que se basan.";
        }
    }
}
