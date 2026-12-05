import { computeGraphLayout } from "/js/graphLayout.js";

const NODE_STYLES = {
  idle: { fill: "#FFFFFF", stroke: "#5C5C5C", text: "#191919", lineWidth: 1.5, dashed: false },
  visited: { fill: "#EAE7E1", stroke: "#191919", text: "#191919", lineWidth: 2, dashed: false },
  origin: { fill: "#E96A26", stroke: "#191919", text: "#FFFFFF", lineWidth: 2, dashed: false },
  found: { fill: "#2D7A4F", stroke: "#191919", text: "#FFFFFF", lineWidth: 2, dashed: false },
  offline: { fill: "#FDF2F1", stroke: "#B83227", text: "#B83227", lineWidth: 1.8, dashed: true }
};

export class NetworkCanvasView {
  constructor(canvas, tooltip, onNodeToggle) {
    this.canvas = canvas;
    this.tooltip = tooltip;
    this.onNodeToggle = onNodeToggle;
    this.topology = null;
    this.nodePositions = new Map();
    this.nodeStates = new Map();
    this.activePackets = [];
    this.activeEdges = new Map();
    this.draggingNodeId = null;
    this.dragMoved = false;
    this.hoveredNodeId = null;

    this.bindEvents();
    this.resize();
    requestAnimationFrame(now => this.renderFrame(now));
  }

  setTopology(topology, resetLayout) {
    this.topology = topology;
    if (resetLayout) {
      this.resize();
      this.nodePositions = computeGraphLayout(
        topology,
        this.canvas.clientWidth,
        this.canvas.clientHeight
      );
      this.resetVisuals();
    }
  }

  resetVisuals() {
    this.nodeStates.clear();
    this.activePackets = [];
    this.activeEdges.clear();
  }

  applyEvent(evt, hopDelayMs) {
    const packetDuration = Math.max(100, hopDelayMs * 0.85);

    if (evt.kind === "SearchStarted") {
      this.nodeStates.set(evt.fromNodeId, "origin");
    } else if (evt.kind === "MessageSent") {
      this.markEdgeActive(evt.fromNodeId, evt.toNodeId, "query");
      this.spawnPacket(evt.fromNodeId, evt.toNodeId, "query", packetDuration);
    } else if (evt.kind === "MessageReceived") {
      const current = this.nodeStates.get(evt.toNodeId);
      if (current !== "origin" && current !== "found") {
        this.nodeStates.set(evt.toNodeId, "visited");
      }
    } else if (evt.kind === "MessageDroppedNodeOffline") {
      this.markEdgeActive(evt.fromNodeId, evt.toNodeId, "error");
    } else if (evt.kind === "ResourceLocated") {
      this.nodeStates.set(evt.fromNodeId, "found");
    } else if (evt.kind === "ReplySent") {
      this.markEdgeActive(evt.fromNodeId, evt.toNodeId, "reply");
      this.spawnPacket(evt.fromNodeId, evt.toNodeId, "reply", packetDuration);
    }
  }

  resize() {
    const rect = this.canvas.getBoundingClientRect();
    const dpr = window.devicePixelRatio || 1;
    this.canvas.width = Math.max(1, Math.floor(rect.width * dpr));
    this.canvas.height = Math.max(1, Math.floor(rect.height * dpr));
    this.canvas.getContext("2d").setTransform(dpr, 0, 0, dpr, 0, 0);
  }

  bindEvents() {
    window.addEventListener("resize", () => this.resize());
    this.canvas.addEventListener("mousedown", event => this.handleMouseDown(event));
    window.addEventListener("mousemove", event => this.handleMouseMove(event));
    window.addEventListener("mouseup", () => this.handleMouseUp());
  }

  spawnPacket(fromNodeId, toNodeId, kind, durationMs) {
    this.activePackets.push({
      fromNodeId,
      toNodeId,
      kind,
      startTime: performance.now(),
      durationMs
    });
  }

  markEdgeActive(nodeA, nodeB, kind) {
    const key = nodeA < nodeB ? `${nodeA}|${nodeB}` : `${nodeB}|${nodeA}`;
    this.activeEdges.set(key, { kind, until: performance.now() + 900 });
  }

  renderFrame(now) {
    const ctx = this.canvas.getContext("2d");
    ctx.clearRect(0, 0, this.canvas.clientWidth, this.canvas.clientHeight);

    if (this.topology) {
      this.drawEdges(ctx, now);
      this.drawPackets(ctx, now);
      this.drawNodes(ctx);
    }

    requestAnimationFrame(frameTime => this.renderFrame(frameTime));
  }

  drawEdges(ctx, now) {
    for (const edge of this.topology.edges) {
      const posA = this.nodePositions.get(edge.sourceNodeId);
      const posB = this.nodePositions.get(edge.targetNodeId);
      if (!posA || !posB) {
        continue;
      }

      const key = edge.sourceNodeId < edge.targetNodeId
        ? `${edge.sourceNodeId}|${edge.targetNodeId}`
        : `${edge.targetNodeId}|${edge.sourceNodeId}`;
      const active = this.activeEdges.get(key);
      const style = this.resolveEdgeStyle(active, key, now);

      ctx.strokeStyle = style.color;
      ctx.lineWidth = style.width;
      ctx.beginPath();
      ctx.moveTo(posA.x, posA.y);
      ctx.lineTo(posB.x, posB.y);
      ctx.stroke();
    }
  }

  resolveEdgeStyle(active, key, now) {
    if (!active || active.until <= now) {
      if (active) {
        this.activeEdges.delete(key);
      }
      return { color: "#C8C3B8", width: 1.4 };
    }

    if (active.kind === "reply") {
      return { color: "#2D7A4F", width: 2.6 };
    }

    if (active.kind === "error") {
      return { color: "#B83227", width: 2.4 };
    }

    return { color: "#E96A26", width: 2.6 };
  }

  drawPackets(ctx, now) {
    const remaining = [];

    for (const packet of this.activePackets) {
      const progress = (now - packet.startTime) / packet.durationMs;
      if (progress >= 1) {
        continue;
      }

      remaining.push(packet);
      const from = this.nodePositions.get(packet.fromNodeId);
      const to = this.nodePositions.get(packet.toNodeId);
      if (!from || !to) {
        continue;
      }

      const x = from.x + (to.x - from.x) * progress;
      const y = from.y + (to.y - from.y) * progress;

      ctx.fillStyle = packet.kind === "reply" ? "#2D7A4F" : "#E96A26";
      ctx.strokeStyle = "#191919";
      ctx.lineWidth = 1.2;
      ctx.beginPath();
      ctx.arc(x, y, 5.5, 0, Math.PI * 2);
      ctx.fill();
      ctx.stroke();
    }

    this.activePackets = remaining;
  }

  drawNodes(ctx) {
    for (const node of this.topology.nodes) {
      const pos = this.nodePositions.get(node.nodeId);
      if (!pos) {
        continue;
      }

      const visualState = !node.isOnline
        ? "offline"
        : (this.nodeStates.get(node.nodeId) || "idle");
      const style = NODE_STYLES[visualState];
      const radius = this.hoveredNodeId === node.nodeId ? 21 : 18;

      ctx.save();
      ctx.fillStyle = style.fill;
      ctx.strokeStyle = style.stroke;
      ctx.lineWidth = style.lineWidth;
      if (style.dashed) {
        ctx.setLineDash([4, 3]);
      }

      ctx.beginPath();
      ctx.arc(pos.x, pos.y, radius, 0, Math.PI * 2);
      ctx.fill();
      ctx.stroke();
      ctx.restore();

      ctx.fillStyle = style.text;
      ctx.font = '500 12px "Cascadia Mono", Consolas, monospace';
      ctx.textAlign = "center";
      ctx.textBaseline = "middle";
      ctx.fillText(node.nodeId, pos.x, pos.y);
    }
  }

  handleMouseDown(event) {
    const point = this.getCanvasPoint(event);
    const hit = this.findNodeAt(point.x, point.y);
    if (hit) {
      this.draggingNodeId = hit.nodeId;
      this.dragMoved = false;
    }
  }

  handleMouseMove(event) {
    const point = this.getCanvasPoint(event);

    if (this.draggingNodeId) {
      this.dragMoved = true;
      this.nodePositions.set(this.draggingNodeId, {
        x: Math.max(28, Math.min(this.canvas.clientWidth - 28, point.x)),
        y: Math.max(28, Math.min(this.canvas.clientHeight - 28, point.y))
      });
      this.tooltip.classList.add("hidden");
      return;
    }

    const hit = this.findNodeAt(point.x, point.y);
    this.hoveredNodeId = hit ? hit.nodeId : null;
    this.canvas.style.cursor = hit ? "pointer" : "default";
    this.renderTooltip(hit, point);
  }

  handleMouseUp() {
    if (!this.draggingNodeId) {
      return;
    }

    const nodeId = this.draggingNodeId;
    const moved = this.dragMoved;
    this.draggingNodeId = null;

    if (!moved && this.topology) {
      const node = this.topology.nodes.find(item => item.nodeId === nodeId);
      if (node) {
        this.onNodeToggle(nodeId, !node.isOnline);
      }
    }
  }

  renderTooltip(node, point) {
    if (!node) {
      this.tooltip.classList.add("hidden");
      return;
    }

    this.tooltip.replaceChildren();
    const title = document.createElement("strong");
    title.textContent = node.nodeId;
    this.tooltip.append(
      title,
      document.createTextNode(` · ${node.isOnline ? "ON" : "OFF"}`),
      document.createElement("br"),
      document.createTextNode(`Resources: ${node.resources.join(", ")}`),
      document.createElement("br"),
      document.createTextNode(`Neighbors (${node.neighbors.length}): ${node.neighbors.join(", ")}`)
    );

    this.tooltip.style.left = `${point.x + 14}px`;
    this.tooltip.style.top = `${point.y + 14}px`;
    this.tooltip.classList.remove("hidden");
  }

  findNodeAt(x, y) {
    if (!this.topology) {
      return null;
    }

    return this.topology.nodes.find(node => {
      const pos = this.nodePositions.get(node.nodeId);
      return pos && Math.hypot(pos.x - x, pos.y - y) <= 21;
    }) || null;
  }

  getCanvasPoint(event) {
    const rect = this.canvas.getBoundingClientRect();
    return {
      x: event.clientX - rect.left,
      y: event.clientY - rect.top
    };
  }
}
