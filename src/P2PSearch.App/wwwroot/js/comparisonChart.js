export class ComparisonChartView {
  constructor(canvas, summaryElement) {
    this.canvas = canvas;
    this.summaryElement = summaryElement;
  }

  setPending(message) {
    this.summaryElement.textContent = message;
  }

  render(data) {
    this.renderSummary(data);
    this.renderChart(data.flooding, data.randomWalk);
  }

  renderSummary(data) {
    const table = document.createElement("table");
    table.className = "compare-table";

    const headRow = document.createElement("tr");
    for (const label of ["Algoritmo", "Média Msgs", "Faixa", "Nós", "Acerto"]) {
      const th = document.createElement("th");
      th.textContent = label;
      headRow.appendChild(th);
    }

    const thead = document.createElement("thead");
    thead.appendChild(headRow);
    table.appendChild(thead);

    const tbody = document.createElement("tbody");
    tbody.appendChild(this.buildStatsRow("Flooding", data.flooding));
    tbody.appendChild(this.buildStatsRow(`RandomWalk (${data.randomWalk.trials})`, data.randomWalk));
    table.appendChild(tbody);

    const trialsBlock = document.createElement("div");
    trialsBlock.className = "compare-trials";
    trialsBlock.textContent = `Execuções: [${data.randomWalk.messageCountsPerTrial.join(", ")}]`;

    this.summaryElement.replaceChildren(table, trialsBlock);
  }

  buildStatsRow(label, stats) {
    const row = document.createElement("tr");
    const cells = [
      label,
      String(stats.averageMessages),
      `${stats.minMessages}-${stats.maxMessages}`,
      String(stats.averageNodesInvolved),
      `${stats.successRate}%`
    ];

    for (const text of cells) {
      const td = document.createElement("td");
      td.textContent = text;
      row.appendChild(td);
    }

    return row;
  }

  renderChart(flooding, randomWalk) {
    const ctx = this.canvas.getContext("2d");
    const width = this.canvas.width;
    const height = this.canvas.height;
    ctx.clearRect(0, 0, width, height);

    const pad = { top: 20, right: 12, bottom: 24, left: 32 };
    const plotW = width - pad.left - pad.right;
    const plotH = height - pad.top - pad.bottom;
    const maxVal = Math.max(1, flooding.averageMessages, ...randomWalk.messageCountsPerTrial);

    this.drawAxes(ctx, pad, width, height);
    this.drawTrialBars(ctx, pad, plotW, plotH, height, maxVal, randomWalk.messageCountsPerTrial);
    this.drawFloodingReferenceLine(ctx, pad, width, height, plotH, maxVal, flooding.averageMessages);
  }

  drawAxes(ctx, pad, width, height) {
    ctx.strokeStyle = "#D4D0C8";
    ctx.lineWidth = 1;
    ctx.beginPath();
    ctx.moveTo(pad.left, pad.top);
    ctx.lineTo(pad.left, height - pad.bottom);
    ctx.lineTo(width - pad.right, height - pad.bottom);
    ctx.stroke();
  }

  drawTrialBars(ctx, pad, plotW, plotH, height, maxVal, values) {
    const slotWidth = plotW / Math.max(1, values.length);
    const barWidth = Math.max(3, slotWidth * 0.65);

    ctx.fillStyle = "#5C5C5C";
    values.forEach((value, index) => {
      const barHeight = (value / maxVal) * plotH;
      const x = pad.left + index * slotWidth + (slotWidth - barWidth) / 2;
      const y = height - pad.bottom - barHeight;
      ctx.fillRect(x, y, barWidth, barHeight);
    });
  }

  drawFloodingReferenceLine(ctx, pad, width, height, plotH, maxVal, floodingMessages) {
    const lineY = height - pad.bottom - (floodingMessages / maxVal) * plotH;

    ctx.strokeStyle = "#E96A26";
    ctx.lineWidth = 1.8;
    ctx.setLineDash([4, 3]);
    ctx.beginPath();
    ctx.moveTo(pad.left, lineY);
    ctx.lineTo(width - pad.right, lineY);
    ctx.stroke();
    ctx.setLineDash([]);

    ctx.fillStyle = "#5C5C5C";
    ctx.font = '10px "Cascadia Mono", Consolas, monospace';
    ctx.fillText(String(maxVal), 4, pad.top + 4);
    ctx.fillText("0", 14, height - pad.bottom);

    ctx.fillStyle = "#E96A26";
    ctx.fillText(`Flooding: ${floodingMessages}`, pad.left + 4, Math.max(12, lineY - 5));
  }
}
