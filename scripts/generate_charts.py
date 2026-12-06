from __future__ import annotations

import argparse
import csv
from dataclasses import dataclass
from pathlib import Path
from typing import Callable

import matplotlib

matplotlib.use("Agg")
import matplotlib.pyplot as plt

FLOODING_COLOR = "#E96A26"
RANDOM_WALK_COLOR = "#2B5B84"
SUCCESS_COLOR = "#2D7A4F"
BACKGROUND_COLOR = "#F7F5F0"
CARD_COLOR = "#FFFFFF"
GRID_COLOR = "#E2DED4"
TEXT_COLOR = "#191919"
MUTED_TEXT_COLOR = "#5C5C5C"


@dataclass(frozen=True)
class BenchmarkRow:
    topology: str
    num_nodes: int
    min_neighbors: int
    max_neighbors: int
    origin_node: str
    resource_id: str
    ttl: int
    flooding_messages: float
    flooding_nodes: float
    flooding_hit_rate: float
    rw_trials: int
    rw_avg_messages: float
    rw_min_messages: int
    rw_max_messages: int
    rw_avg_nodes: float
    rw_hit_rate: float
    rw_trial_messages: tuple[int, ...]

    @property
    def rw_message_spread(self) -> int:
        return self.rw_max_messages - self.rw_min_messages


def parse_args() -> argparse.Namespace:
    repo_root = Path(__file__).resolve().parent.parent
    parser = argparse.ArgumentParser(description="Gera graficos comparativos a partir do CSV de benchmark.")
    parser.add_argument(
        "--csv",
        type=Path,
        default=repo_root / "results" / "csvs" / "benchmark-results.csv",
        help="Caminho para o arquivo CSV de resultados.",
    )
    parser.add_argument(
        "--output",
        type=Path,
        default=repo_root / "results" / "images",
        help="Diretorio de saida para os graficos PNG.",
    )
    return parser.parse_args()


def load_benchmark_rows(csv_path: Path) -> list[BenchmarkRow]:
    if not csv_path.exists():
        raise FileNotFoundError(f"Arquivo CSV nao encontrado: {csv_path}")

    rows: list[BenchmarkRow] = []
    with csv_path.open("r", encoding="utf-8", newline="") as handle:
        reader = csv.DictReader(handle)
        for raw in reader:
            trial_series = tuple(
                int(item.strip())
                for item in raw["rw_trial_messages"].split(";")
                if item.strip()
            )
            rows.append(
                BenchmarkRow(
                    topology=raw["topology"],
                    num_nodes=int(raw["num_nodes"]),
                    min_neighbors=int(raw["min_neighbors"]),
                    max_neighbors=int(raw["max_neighbors"]),
                    origin_node=raw["origin_node"],
                    resource_id=raw["resource_id"],
                    ttl=int(raw["ttl"]),
                    flooding_messages=float(raw["flooding_messages"]),
                    flooding_nodes=float(raw["flooding_nodes"]),
                    flooding_hit_rate=float(raw["flooding_hit_rate"]),
                    rw_trials=int(raw["rw_trials"]),
                    rw_avg_messages=float(raw["rw_avg_messages"]),
                    rw_min_messages=int(raw["rw_min_messages"]),
                    rw_max_messages=int(raw["rw_max_messages"]),
                    rw_avg_nodes=float(raw["rw_avg_nodes"]),
                    rw_hit_rate=float(raw["rw_hit_rate"]),
                    rw_trial_messages=trial_series,
                )
            )

    if not rows:
        raise ValueError(f"Nenhuma linha encontrada no CSV: {csv_path}")

    return rows


def format_scenario_label(topology: str) -> str:
    if " (" in topology:
        prefix, suffix = topology.split(" (", maxsplit=1)
        return f"{prefix}\n({suffix}"
    return topology


def format_pt_number(value: float, decimals: int = 1) -> str:
    if decimals == 0 or value.is_integer():
        return f"{int(round(value))}"
    return f"{value:.{decimals}f}".replace(".", ",")


def style_axes(ax: plt.Axes) -> None:
    ax.set_facecolor(CARD_COLOR)
    ax.grid(axis="y", color=GRID_COLOR, linestyle="-", linewidth=0.8, zorder=0)
    ax.set_axisbelow(True)
    ax.spines["top"].set_visible(False)
    ax.spines["right"].set_visible(False)
    ax.spines["left"].set_color("#BDB8AC")
    ax.spines["bottom"].set_color("#BDB8AC")
    ax.tick_params(colors=TEXT_COLOR, labelsize=9)


def render_grouped_comparison_chart(
    rows: list[BenchmarkRow],
    output_path: Path,
    title: str,
    subtitle: str,
    y_label: str,
    flooding_label: str,
    rw_label: str,
    rw_color: str,
    flooding_extractor: Callable[[BenchmarkRow], float],
    rw_extractor: Callable[[BenchmarkRow], float],
    value_formatter: Callable[[float], str],
    y_max: float | None = None,
) -> Path:
    fig, ax = plt.subplots(figsize=(11.2, 6.3), dpi=200)
    fig.patch.set_facecolor(BACKGROUND_COLOR)
    style_axes(ax)

    indices = list(range(len(rows)))
    bar_width = 0.36
    left_positions = [index - bar_width / 2 for index in indices]
    right_positions = [index + bar_width / 2 for index in indices]

    flooding_values = [flooding_extractor(row) for row in rows]
    rw_values = [rw_extractor(row) for row in rows]

    flooding_bars = ax.bar(
        left_positions,
        flooding_values,
        width=bar_width,
        color=FLOODING_COLOR,
        label=flooding_label,
        zorder=3,
    )
    rw_bars = ax.bar(
        right_positions,
        rw_values,
        width=bar_width,
        color=rw_color,
        label=rw_label,
        zorder=3,
    )

    peak_value = max(flooding_values + rw_values + [1.0])
    upper_limit = y_max if y_max is not None else peak_value * 1.18
    ax.set_ylim(0, upper_limit)

    for bar, value in zip(flooding_bars, flooding_values):
        ax.text(
            bar.get_x() + bar.get_width() / 2,
            bar.get_height() + upper_limit * 0.015,
            value_formatter(value),
            ha="center",
            va="bottom",
            fontsize=8.5,
            fontweight="bold",
            color="#B5440B",
        )

    for bar, value in zip(rw_bars, rw_values):
        ax.text(
            bar.get_x() + bar.get_width() / 2,
            bar.get_height() + upper_limit * 0.015,
            value_formatter(value),
            ha="center",
            va="bottom",
            fontsize=8.5,
            fontweight="bold",
            color=rw_color,
        )

    ax.set_xticks(indices)
    ax.set_xticklabels([format_scenario_label(row.topology) for row in rows], fontsize=8.5)
    ax.set_ylabel(y_label, fontsize=10, fontweight="bold", color=MUTED_TEXT_COLOR)
    ax.legend(frameon=False, loc="upper right", ncol=2, fontsize=9.5)

    fig.suptitle(title, x=0.06, y=0.96, ha="left", fontsize=15, fontweight="bold", color=TEXT_COLOR)
    fig.text(0.06, 0.91, subtitle, ha="left", fontsize=10, color=MUTED_TEXT_COLOR)
    fig.tight_layout(rect=(0.02, 0.02, 0.99, 0.89))

    output_path.parent.mkdir(parents=True, exist_ok=True)
    fig.savefig(output_path, dpi=200, facecolor=BACKGROUND_COLOR)
    plt.close(fig)
    return output_path


def select_variance_rows(rows: list[BenchmarkRow], limit: int = 4) -> list[BenchmarkRow]:
    indexed = list(enumerate(rows))
    ranked = sorted(
        indexed,
        key=lambda item: (item[1].rw_message_spread, item[1].num_nodes, item[0]),
        reverse=True,
    )
    selected_indices = sorted(index for index, _ in ranked[:limit])
    return [rows[index] for index in selected_indices]


def render_variance_chart(rows: list[BenchmarkRow], output_path: Path) -> Path:
    featured_rows = select_variance_rows(rows, limit=4)
    fig, axes = plt.subplots(2, 2, figsize=(11.2, 6.3), dpi=200)
    fig.patch.set_facecolor(BACKGROUND_COLOR)
    flat_axes = list(axes.flat)

    for ax, row in zip(flat_axes, featured_rows):
        style_axes(ax)
        trials = list(range(1, len(row.rw_trial_messages) + 1))
        ax.bar(
            trials,
            row.rw_trial_messages,
            width=0.68,
            color=RANDOM_WALK_COLOR,
            label="RandomWalk (por execução)",
            zorder=3,
        )
        ax.axhline(
            row.flooding_messages,
            color=FLOODING_COLOR,
            linestyle="--",
            linewidth=1.8,
            label="Flooding",
            zorder=4,
        )
        peak = max([row.flooding_messages, *row.rw_trial_messages, 1])
        ax.set_ylim(0, peak * 1.18)
        ax.set_title(
            f"{row.topology}  ·  Média: {format_pt_number(row.rw_avg_messages)} ({row.rw_min_messages}-{row.rw_max_messages})  ·  Acerto: {format_pt_number(row.rw_hit_rate, 0)}%",
            fontsize=9.5,
            fontweight="bold",
            color=TEXT_COLOR,
            loc="left",
            pad=8,
        )
        ax.text(
            len(trials) + 0.3,
            row.flooding_messages + peak * 0.025,
            f"Flooding: {format_pt_number(row.flooding_messages, 0)}",
            ha="right",
            va="bottom",
            fontsize=8.5,
            fontweight="bold",
            color="#B5440B",
        )
        ax.set_xlabel("Execuções", fontsize=8.5, color=MUTED_TEXT_COLOR)
        ax.set_ylabel("Mensagens", fontsize=8.5, color=MUTED_TEXT_COLOR)

    for unused_ax in flat_axes[len(featured_rows) :]:
        unused_ax.set_visible(False)

    fig.suptitle(
        "Não Determinismo do RandomWalk por Execução",
        x=0.05,
        y=0.96,
        ha="left",
        fontsize=15,
        fontweight="bold",
        color=TEXT_COLOR,
    )
    fig.text(
        0.05,
        0.91,
        "Contagem de mensagens em cada execução do RandomWalk comparada à linha tracejada do Flooding",
        ha="left",
        fontsize=10,
        color=MUTED_TEXT_COLOR,
    )
    fig.tight_layout(rect=(0.01, 0.01, 0.99, 0.89))

    output_path.parent.mkdir(parents=True, exist_ok=True)
    fig.savefig(output_path, dpi=200, facecolor=BACKGROUND_COLOR)
    plt.close(fig)
    return output_path


def generate_all_charts(csv_path: Path, output_dir: Path) -> list[Path]:
    rows = load_benchmark_rows(csv_path)
    trials_count = rows[0].rw_trials

    return [
        render_grouped_comparison_chart(
            rows=rows,
            output_path=output_dir / "mensagens-flooding-vs-randomwalk.png",
            title="Mensagens Trocadas: Flooding vs. RandomWalk",
            subtitle=f"Total de mensagens no Flooding (1 execução) vs. média de {trials_count} execuções no RandomWalk",
            y_label="Mensagens",
            flooding_label="Flooding",
            rw_label="RandomWalk (média)",
            rw_color=RANDOM_WALK_COLOR,
            flooding_extractor=lambda row: row.flooding_messages,
            rw_extractor=lambda row: row.rw_avg_messages,
            value_formatter=lambda value: format_pt_number(value, 1),
        ),
        render_grouped_comparison_chart(
            rows=rows,
            output_path=output_dir / "taxa-sucesso-flooding-vs-randomwalk.png",
            title="Taxa de Sucesso: Flooding vs. RandomWalk",
            subtitle="Percentual de buscas que localizaram o recurso dentro do TTL",
            y_label="Taxa de Acerto (%)",
            flooding_label="Flooding",
            rw_label=f"RandomWalk ({trials_count} exec.)",
            rw_color=SUCCESS_COLOR,
            flooding_extractor=lambda row: row.flooding_hit_rate,
            rw_extractor=lambda row: row.rw_hit_rate,
            value_formatter=lambda value: f"{format_pt_number(value, 0)}%",
            y_max=114,
        ),
        render_grouped_comparison_chart(
            rows=rows,
            output_path=output_dir / "nos-envolvidos-flooding-vs-randomwalk.png",
            title="Nós Envolvidos: Flooding vs. RandomWalk",
            subtitle="Quantidade média de nós distintos visitados por busca em cada cenário",
            y_label="Nós Envolvidos",
            flooding_label="Flooding",
            rw_label="RandomWalk (média)",
            rw_color=RANDOM_WALK_COLOR,
            flooding_extractor=lambda row: row.flooding_nodes,
            rw_extractor=lambda row: row.rw_avg_nodes,
            value_formatter=lambda value: format_pt_number(value, 1),
        ),
        render_variance_chart(
            rows=rows,
            output_path=output_dir / "variancia-randomwalk-execucoes.png",
        ),
    ]


def main() -> None:
    args = parse_args()
    generated = generate_all_charts(args.csv, args.output)
    for path in generated:
        print(f"Grafico gerado: {path}")


if __name__ == "__main__":
    main()
