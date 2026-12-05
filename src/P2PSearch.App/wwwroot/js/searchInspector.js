export class SearchInspectorView {
  constructor(elements) {
    this.statusElement = elements.metricStatus;
    this.foundAtElement = elements.metricFoundAt;
    this.messagesElement = elements.metricMessages;
    this.nodesElement = elements.metricNodes;
    this.logElement = elements.eventLog;
  }

  reset(statusText = "Idle") {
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
    this.statusElement.textContent = result.found ? "Found" : "Not Found";
    this.foundAtElement.textContent = result.foundAtNodeId || "-";
    this.messagesElement.textContent = String(result.totalMessagesExchanged);
    this.nodesElement.textContent = String(result.totalNodesInvolved);

    const outcome = result.found ? `FOUND @ ${result.foundAtNodeId}` : "NOT FOUND";
    this.appendRow(
      "END",
      "DONE",
      `${outcome} · ${result.totalMessagesExchanged} msgs · ${result.totalNodesInvolved} nodes · ${result.elapsedMs}ms`,
      result.found ? "reply" : "warn"
    );
  }

  logError(message) {
    this.statusElement.textContent = "Error";
    this.appendRow("ERR", "FAIL", message, "error");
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
      return { seq, tag: "START", detail: `${evt.fromNodeId} -> ${evt.resourceId} (ttl ${evt.remainingTtl})`, level: "query" };
    case "MessageSent":
      return { seq, tag: "SEND", detail: `${evt.fromNodeId} -> ${evt.toNodeId} (ttl ${evt.remainingTtl})`, level: "query" };
    case "MessageDroppedDuplicate":
      return { seq, tag: "DUP", detail: `${evt.toNodeId} dropped dup from ${evt.fromNodeId}`, level: "warn" };
    case "MessageDroppedTtlExpired":
      return { seq, tag: "TTL=0", detail: `${evt.toNodeId} discarded`, level: "warn" };
    case "MessageDroppedNodeOffline":
      return { seq, tag: "OFF", detail: `${evt.fromNodeId} -> ${evt.toNodeId} unreachable`, level: "error" };
    case "ResourceLocated":
      return { seq, tag: "FOUND", detail: `${evt.resourceId} at ${evt.fromNodeId}`, level: "reply" };
    case "ReplySent":
      return { seq, tag: "REPLY", detail: `${evt.fromNodeId} -> ${evt.toNodeId}`, level: "reply" };
    case "ReplyArrivedAtOrigin":
      return { seq, tag: "ORIGIN", detail: `informed by ${evt.fromNodeId}`, level: "reply" };
    default:
      return null;
  }
}
