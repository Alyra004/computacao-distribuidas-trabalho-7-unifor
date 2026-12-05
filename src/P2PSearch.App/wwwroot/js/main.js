import {
  compareAlgorithms,
  fetchActiveTopology,
  fetchTopologyList,
  loadTopologyFile,
  openSearchStream,
  parseTopologyText,
  setNodeOnline
} from "/js/apiClient.js";
import { ComparisonChartView } from "/js/comparisonChart.js";
import { NetworkCanvasView } from "/js/networkCanvas.js";
import { SearchInspectorView } from "/js/searchInspector.js";

const dom = {
  activityDot: document.getElementById("activityDot"),
  topologyBadge: document.getElementById("topologyBadge"),
  topologySelect: document.getElementById("topologySelect"),
  loadFileBtn: document.getElementById("loadFileBtn"),
  openCustomModalBtn: document.getElementById("openCustomModalBtn"),
  topologyErrorBox: document.getElementById("topologyErrorBox"),
  originNodeSelect: document.getElementById("originNodeSelect"),
  resourceSelect: document.getElementById("resourceSelect"),
  ttlInput: document.getElementById("ttlInput"),
  algoSelect: document.getElementById("algoSelect"),
  hopDelayInput: document.getElementById("hopDelayInput"),
  hopDelayValue: document.getElementById("hopDelayValue"),
  runSearchBtn: document.getElementById("runSearchBtn"),
  trialsInput: document.getElementById("trialsInput"),
  compareBtn: document.getElementById("compareBtn"),
  networkCanvas: document.getElementById("networkCanvas"),
  nodeTooltip: document.getElementById("nodeTooltip"),
  metricStatus: document.getElementById("metricStatus"),
  metricFoundAt: document.getElementById("metricFoundAt"),
  metricMessages: document.getElementById("metricMessages"),
  metricNodes: document.getElementById("metricNodes"),
  tabTraceBtn: document.getElementById("tabTraceBtn"),
  tabCompareBtn: document.getElementById("tabCompareBtn"),
  traceTabPanel: document.getElementById("traceTabPanel"),
  compareTabPanel: document.getElementById("compareTabPanel"),
  compareCanvas: document.getElementById("compareCanvas"),
  compareSummary: document.getElementById("compareSummary"),
  eventLog: document.getElementById("eventLog"),
  clearLogBtn: document.getElementById("clearLogBtn"),
  customModal: document.getElementById("customModal"),
  closeCustomModalBtn: document.getElementById("closeCustomModalBtn"),
  fileUploadInput: document.getElementById("fileUploadInput"),
  customConfigText: document.getElementById("customConfigText"),
  modalErrorBox: document.getElementById("modalErrorBox"),
  applyCustomConfigBtn: document.getElementById("applyCustomConfigBtn")
};

let activeTopology = null;
let closeActiveStream = null;

const inspector = new SearchInspectorView(dom);
const comparisonChart = new ComparisonChartView(dom.compareCanvas, dom.compareSummary);
const networkCanvas = new NetworkCanvasView(dom.networkCanvas, dom.nodeTooltip, handleNodeToggle);

async function initialize() {
  bindControls();
  const [files, topology] = await Promise.all([fetchTopologyList(), fetchActiveTopology()]);
  populateTopologyFiles(files);
  applyTopology(topology, true);
}

function bindControls() {
  dom.hopDelayInput.addEventListener("input", () => {
    dom.hopDelayValue.textContent = `${dom.hopDelayInput.value} ms`;
  });

  dom.loadFileBtn.addEventListener("click", handleLoadTopologyFile);
  dom.runSearchBtn.addEventListener("click", handleRunSearch);
  dom.compareBtn.addEventListener("click", handleCompare);
  dom.clearLogBtn.addEventListener("click", () => inspector.clearLog());
  dom.tabTraceBtn.addEventListener("click", () => switchTab("trace"));
  dom.tabCompareBtn.addEventListener("click", () => switchTab("compare"));

  dom.openCustomModalBtn.addEventListener("click", () => {
    setAlert(dom.modalErrorBox, "");
    dom.customModal.classList.remove("hidden");
  });
  dom.closeCustomModalBtn.addEventListener("click", () => {
    dom.customModal.classList.add("hidden");
  });
  dom.fileUploadInput.addEventListener("change", handleFilePicked);
  dom.applyCustomConfigBtn.addEventListener("click", handleApplyCustomConfig);
}

function switchTab(tabName) {
  const isTrace = tabName === "trace";
  dom.tabTraceBtn.classList.toggle("active", isTrace);
  dom.tabCompareBtn.classList.toggle("active", !isTrace);
  dom.tabTraceBtn.setAttribute("aria-selected", String(isTrace));
  dom.tabCompareBtn.setAttribute("aria-selected", String(!isTrace));
  dom.traceTabPanel.classList.toggle("hidden", !isTrace);
  dom.compareTabPanel.classList.toggle("hidden", isTrace);
}

function populateTopologyFiles(files) {
  dom.topologySelect.replaceChildren();
  for (const file of files) {
    const option = document.createElement("option");
    option.value = file;
    option.textContent = file;
    dom.topologySelect.appendChild(option);
  }
}

async function handleLoadTopologyFile() {
  const fileName = dom.topologySelect.value;
  if (!fileName) {
    return;
  }

  setAlert(dom.topologyErrorBox, "");
  try {
    const topology = await loadTopologyFile(fileName);
    applyTopology(topology, true);
  } catch (error) {
    setAlert(dom.topologyErrorBox, error.message);
  }
}

function handleFilePicked(event) {
  const file = event.target.files?.[0];
  if (!file) {
    return;
  }

  const reader = new FileReader();
  reader.onload = () => {
    dom.customConfigText.value = String(reader.result || "");
  };
  reader.readAsText(file);
}

async function handleApplyCustomConfig() {
  setAlert(dom.modalErrorBox, "");
  const fileName = dom.fileUploadInput.files?.[0]?.name || "custom.cfg";

  try {
    const topology = await parseTopologyText(fileName, dom.customConfigText.value);
    applyTopology(topology, true);
    dom.customModal.classList.add("hidden");
  } catch (error) {
    setAlert(dom.modalErrorBox, error.message);
  }
}

async function handleNodeToggle(nodeId, isOnline) {
  try {
    const updated = await setNodeOnline(nodeId, isOnline);
    applyTopology(updated, false);
  } catch (error) {
    setAlert(dom.topologyErrorBox, error.message);
  }
}

function handleRunSearch() {
  if (!activeTopology) {
    return;
  }

  if (closeActiveStream) {
    closeActiveStream();
    closeActiveStream = null;
  }

  switchTab("trace");
  networkCanvas.resetVisuals();
  inspector.clearLog();
  inspector.reset("Buscando");
  setSearchBusy(true);

  const hopDelayMs = Number(dom.hopDelayInput.value) || 0;
  closeActiveStream = openSearchStream(
    {
      nodeId: dom.originNodeSelect.value,
      resourceId: dom.resourceSelect.value,
      ttl: Number(dom.ttlInput.value),
      algo: dom.algoSelect.value,
      hopDelayMs
    },
    {
      onEvent: evt => {
        networkCanvas.applyEvent(evt, hopDelayMs);
        inspector.logEvent(evt);
      },
      onResult: result => {
        inspector.applyResult(result);
        finishSearchStream();
      },
      onError: message => {
        inspector.logError(message);
        finishSearchStream();
      },
      onDisconnect: () => {
        finishSearchStream();
      }
    }
  );
}

function finishSearchStream() {
  closeActiveStream = null;
  setSearchBusy(false);
}

function setSearchBusy(isBusy) {
  dom.runSearchBtn.disabled = isBusy;
  dom.activityDot.classList.toggle("active", isBusy);
}

async function handleCompare() {
  if (!activeTopology) {
    return;
  }

  switchTab("compare");
  dom.compareBtn.disabled = true;
  comparisonChart.setPending("Executando testes...");

  try {
    const data = await compareAlgorithms(
      dom.originNodeSelect.value,
      dom.resourceSelect.value,
      Number(dom.ttlInput.value),
      Number(dom.trialsInput.value)
    );
    comparisonChart.render(data);
  } catch (error) {
    comparisonChart.setPending(error.message);
  } finally {
    dom.compareBtn.disabled = false;
  }
}

function applyTopology(topology, resetLayout) {
  activeTopology = topology;
  dom.topologyBadge.textContent =
    `${topology.numNodes} nós · grau ${topology.minNeighbors}-${topology.maxNeighbors}`;

  if (Array.from(dom.topologySelect.options).some(opt => opt.value === topology.name)) {
    dom.topologySelect.value = topology.name;
  }

  networkCanvas.setTopology(topology, resetLayout);
  if (resetLayout) {
    inspector.reset("Ocioso");
  }

  populateSearchSelectors(topology);
}

function populateSearchSelectors(topology) {
  const previousOrigin = dom.originNodeSelect.value;
  const previousResource = dom.resourceSelect.value;
  const resources = new Set();

  dom.originNodeSelect.replaceChildren();
  for (const node of topology.nodes) {
    const option = document.createElement("option");
    option.value = node.nodeId;
    option.textContent = node.isOnline ? node.nodeId : `${node.nodeId} (off)`;
    dom.originNodeSelect.appendChild(option);

    for (const resource of node.resources) {
      resources.add(resource);
    }
  }

  const sortedResources = Array.from(resources).sort();
  dom.resourceSelect.replaceChildren();
  for (const resource of sortedResources) {
    const option = document.createElement("option");
    option.value = resource;
    option.textContent = resource;
    dom.resourceSelect.appendChild(option);
  }

  if (topology.nodes.some(node => node.nodeId === previousOrigin)) {
    dom.originNodeSelect.value = previousOrigin;
  }
  if (sortedResources.includes(previousResource)) {
    dom.resourceSelect.value = previousResource;
  } else if (sortedResources.length > 0) {
    dom.resourceSelect.value = sortedResources[sortedResources.length - 1];
  }
}

function setAlert(element, message) {
  element.textContent = message;
  element.classList.toggle("hidden", !message);
}

initialize();
