async function requestJson(url, options = {}) {
  const response = await fetch(url, options);
  const payload = await response.json();
  if (!response.ok) {
    const message = Array.isArray(payload.errors)
      ? payload.errors.join("\n")
      : (payload.error || "Falha na requisição.");
    throw new Error(message);
  }

  return payload;
}

export function fetchTopologyList() {
  return requestJson("/api/topologies");
}

export function fetchActiveTopology() {
  return requestJson("/api/topology");
}

export function loadTopologyFile(fileName) {
  return requestJson(`/api/topology/load/${encodeURIComponent(fileName)}`, {
    method: "POST"
  });
}

export function parseTopologyText(name, content) {
  return requestJson("/api/topology/parse", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ name, content })
  });
}

export function setNodeOnline(nodeId, isOnline) {
  return requestJson(`/api/nodes/${encodeURIComponent(nodeId)}/status`, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ isOnline })
  });
}

export function compareAlgorithms(originNodeId, resourceId, timeToLive, trials) {
  return requestJson("/api/compare", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ originNodeId, resourceId, timeToLive, trials })
  });
}

export function openSearchStream(params, handlers) {
  const query = new URLSearchParams({
    nodeId: params.nodeId,
    resourceId: params.resourceId,
    ttl: String(params.ttl),
    algo: params.algo,
    hopDelayMs: String(params.hopDelayMs)
  });

  const source = new EventSource(`/api/search/stream?${query.toString()}`);

  source.addEventListener("searchEvent", event => {
    handlers.onEvent(JSON.parse(event.data));
  });

  source.addEventListener("searchResult", event => {
    source.close();
    handlers.onResult(JSON.parse(event.data));
  });

  source.addEventListener("searchError", event => {
    source.close();
    const payload = JSON.parse(event.data);
    handlers.onError(payload.error || "Erro na busca.");
  });

  source.onerror = () => {
    source.close();
    handlers.onDisconnect();
  };

  return () => source.close();
}
