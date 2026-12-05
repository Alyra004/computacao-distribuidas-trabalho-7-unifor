export class SearchInspectorView {
  constructor(elements) {
    this.statusElement = elements.metricStatus;
    this.foundAtElement = elements.metricFoundAt;
    this.messagesElement = elements.metricMessages;
    this.nodesElement = elements.metricNodes;
    this.logElement = elements.eventLog;
  }

  reset(statusText = "Ocioso") {
    this.statusElement.textContent = statusText;
    this.foundAtElement.textContent = "-";
    this.messagesElement.textContent = "0";
    this.nodesElement.textContent = "0";
  }

  clearLog() {
    this.logElement.replaceChildren();
  }

  logEvent(evt) {
    const formatted = formatSearchEvent(evt);
    if (formatted) {
      this.appendRow(formatted.seq, formatted.tag, formatted.detail, formatted.level);
    }
  }

  applyResult(result) {
    this.statusElement.textContent = result.found ? "Encontrado" : "Ausente";
    this.foundAtElement.textContent = result.foundAtNodeId || "-";
    this.messagesElement.textContent = String(result.totalMessagesExchanged);
    this.nodesElement.textContent = String(result.totalNodesInvolved);

    const outcome = result.found ? `ENCONTRADO @ ${result.foundAtNodeId}` : "NÃO ENCONTRADO";
    this.appendRow(
      "FIM",
      "OK",
      `${outcome} · ${result.totalMessagesExchanged} msgs · ${result.totalNodesInvolved} nós · ${result.elapsedMs}ms`,
      result.found ? "reply" : "warn"
    );
  }

  logError(message) {
    this.statusElement.textContent = "Erro";
    this.appendRow("ERR", "FALHA", message, "error");
  }

  appendRow(seqText, tagText, detailText, levelClass) {
    const row = document.createElement("div");
    row.className = `log-entry ${levelClass}`;

    const seq = document.createElement("span");
    seq.className = "log-seq";
    seq.textContent = seqText;

    const tag = document.createElement("span");
    tag.className = "log-tag";
    tag.textContent = tagText;

    const detail = document.createElement("span");
    detail.className = "log-detail";
    detail.textContent = detailText;

    row.append(seq, tag, detail);
    this.logElement.appendChild(row);
    this.logElement.scrollTop = this.logElement.scrollHeight;
  }
}

function formatSearchEvent(evt) {
  const seq = `#${evt.sequenceNumber}`;

  switch (evt.kind) {
    case "SearchStarted":
      return { seq, tag: "INÍCIO", detail: `${evt.fromNodeId} -> ${evt.resourceId} (ttl ${evt.remainingTtl})`, level: "query" };
    case "MessageSent":
      return { seq, tag: "ENVIO", detail: `${evt.fromNodeId} -> ${evt.toNodeId} (ttl ${evt.remainingTtl})`, level: "query" };
    case "MessageDroppedDuplicate":
      return { seq, tag: "DUP", detail: `${evt.toNodeId} descartou dup de ${evt.fromNodeId}`, level: "warn" };
    case "MessageDroppedTtlExpired":
      return { seq, tag: "TTL=0", detail: `${evt.toNodeId} descartou`, level: "warn" };
    case "MessageDroppedNodeOffline":
      return { seq, tag: "OFF", detail: `${evt.fromNodeId} -> ${evt.toNodeId} inacessível`, level: "error" };
    case "ResourceLocated":
      return { seq, tag: "ACHOU", detail: `${evt.resourceId} em ${evt.fromNodeId}`, level: "reply" };
    case "ReplySent":
      return { seq, tag: "RESP", detail: `${evt.fromNodeId} -> ${evt.toNodeId}`, level: "reply" };
    case "ReplyArrivedAtOrigin":
      return { seq, tag: "ORIGEM", detail: `informado por ${evt.fromNodeId}`, level: "reply" };
    default:
      return null;
  }
}
