export function computeGraphLayout(topology, width, height) {
  const safeWidth = width || 800;
  const safeHeight = height || 600;
  const positions = placeNodesInCircle(topology.nodes, safeWidth, safeHeight);
  const idealDistance = Math.min(safeWidth, safeHeight) * 0.25;

  for (let step = 0; step < 120; step++) {
    const forces = createForceAccumulator(topology.nodes);
    applyRepulsionForces(topology.nodes, positions, forces, idealDistance);
    applyAttractionForces(topology.edges, positions, forces, idealDistance);
    applyGravityAndClamp(topology.nodes, positions, forces, safeWidth, safeHeight);
  }

  return positions;
}

function placeNodesInCircle(nodes, width, height) {
  const positions = new Map();
  const centerX = width / 2;
  const centerY = height / 2;
  const radius = Math.max(120, Math.min(width, height) * 0.36);

  nodes.forEach((node, index) => {
    const angle = (2 * Math.PI * index) / nodes.length - Math.PI / 2;
    positions.set(node.nodeId, {
      x: centerX + radius * Math.cos(angle),
      y: centerY + radius * Math.sin(angle)
    });
  });

  return positions;
}

function createForceAccumulator(nodes) {
  const forces = new Map();
  for (const node of nodes) {
    forces.set(node.nodeId, { fx: 0, fy: 0 });
  }
  return forces;
}

function applyRepulsionForces(nodes, positions, forces, idealDistance) {
  for (let i = 0; i < nodes.length; i++) {
    for (let j = i + 1; j < nodes.length; j++) {
      const idA = nodes[i].nodeId;
      const idB = nodes[j].nodeId;
      const posA = positions.get(idA);
      const posB = positions.get(idB);
      const dx = posB.x - posA.x;
      const dy = posB.y - posA.y;
      const dist = Math.max(12, Math.hypot(dx, dy));
      const repulse = (idealDistance * idealDistance) / (dist * 1.9);
      const fx = (dx / dist) * repulse;
      const fy = (dy / dist) * repulse;

      forces.get(idA).fx -= fx;
      forces.get(idA).fy -= fy;
      forces.get(idB).fx += fx;
      forces.get(idB).fy += fy;
    }
  }
}

function applyAttractionForces(edges, positions, forces, idealDistance) {
  for (const edge of edges) {
    const posA = positions.get(edge.sourceNodeId);
    const posB = positions.get(edge.targetNodeId);
    if (!posA || !posB) {
      continue;
    }

    const dx = posB.x - posA.x;
    const dy = posB.y - posA.y;
    const dist = Math.max(1, Math.hypot(dx, dy));
    const attract = (dist - idealDistance * 0.72) * 0.08;
    const fx = (dx / dist) * attract;
    const fy = (dy / dist) * attract;

    forces.get(edge.sourceNodeId).fx += fx;
    forces.get(edge.sourceNodeId).fy += fy;
    forces.get(edge.targetNodeId).fx -= fx;
    forces.get(edge.targetNodeId).fy -= fy;
  }
}

function applyGravityAndClamp(nodes, positions, forces, width, height) {
  const centerX = width / 2;
  const centerY = height / 2;

  for (const node of nodes) {
    const pos = positions.get(node.nodeId);
    const force = forces.get(node.nodeId);
    const gravityX = (centerX - pos.x) * 0.03;
    const gravityY = (centerY - pos.y) * 0.03;

    pos.x = clamp(pos.x + clamp((force.fx + gravityX) * 0.05, -14, 14), 48, width - 48);
    pos.y = clamp(pos.y + clamp((force.fy + gravityY) * 0.05, -14, 14), 48, height - 64);
  }
}

function clamp(value, min, max) {
  return Math.max(min, Math.min(max, value));
}
