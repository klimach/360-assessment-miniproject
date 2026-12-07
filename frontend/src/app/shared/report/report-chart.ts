import {
  Component,
  DestroyRef,
  ElementRef,
  afterRenderEffect,
  computed,
  inject,
  input,
  signal,
  viewChild,
} from '@angular/core';
import {
  BarController,
  BarElement,
  CategoryScale,
  Chart,
  Filler,
  Legend,
  LineElement,
  LinearScale,
  PointElement,
  RadarController,
  RadialLinearScale,
  Tooltip,
} from 'chart.js';
import { Report } from '../../core/api/models';
import { I18n } from '../../core/i18n/i18n';
import { Theme } from '../../core/theme/theme';

Chart.register(
  BarController,
  BarElement,
  CategoryScale,
  Filler,
  Legend,
  LineElement,
  LinearScale,
  PointElement,
  RadarController,
  RadialLinearScale,
  Tooltip,
);

@Component({
  selector: 'app-report-chart',
  template: `<div class="frame" [class.radar]="radar()"><canvas #canvas></canvas></div>`,
  styles: `
    .frame {
      position: relative;
      height: 260px;
    }
    .frame.radar {
      height: 360px;
    }
  `,
})
export class ReportChart {
  readonly report = input.required<Report>();

  private readonly i18n = inject(I18n);
  private readonly theme = inject(Theme);
  private readonly host = inject(ElementRef<HTMLElement>);
  private readonly canvas = viewChild.required<ElementRef<HTMLCanvasElement>>('canvas');
  private readonly systemDark = signal(false);
  private chart: Chart | null = null;

  protected readonly radar = computed(() => this.report().competencies.length >= 3);

  constructor() {
    const media = window.matchMedia('(prefers-color-scheme: dark)');
    this.systemDark.set(media.matches);
    const onChange = (event: MediaQueryListEvent) => this.systemDark.set(event.matches);
    media.addEventListener('change', onChange);

    inject(DestroyRef).onDestroy(() => {
      media.removeEventListener('change', onChange);
      this.chart?.destroy();
    });

    afterRenderEffect(() => {
      this.theme.mode();
      this.systemDark();
      this.render(this.report(), this.radar());
    });
  }

  private render(report: Report, radar: boolean): void {
    const colors = {
      self: this.resolve('--mat-sys-tertiary'),
      others: this.resolve('--mat-sys-primary'),
      text: this.resolve('--mat-sys-on-surface-variant'),
      grid: this.resolve('--mat-sys-outline-variant'),
    };
    const narrow = this.host.nativeElement.clientWidth < 440;
    const labels = report.competencies.map((c) => (radar ? wrapLabel(c.name) : c.name));
    const datasets = [
      {
        label: this.i18n.t('report.others'),
        data: report.competencies.map((c) => c.overall),
        borderColor: colors.others,
        backgroundColor: alpha(colors.others, radar ? 0.18 : 0.85),
        pointBackgroundColor: colors.others,
        fill: true,
        borderRadius: 6,
      },
      {
        label: this.i18n.t('report.self'),
        data: report.competencies.map((c) => (c.self.status === 'Shown' ? c.self.average : null)),
        borderColor: colors.self,
        backgroundColor: alpha(colors.self, radar ? 0.12 : 0.85),
        pointBackgroundColor: colors.self,
        fill: true,
        borderRadius: 6,
      },
    ];

    this.chart?.destroy();
    const font = { family: 'Inter, Roboto, sans-serif' };
    const legend = {
      position: 'bottom' as const,
      labels: { color: colors.text, usePointStyle: true, font },
    };

    this.chart = radar
      ? new Chart(this.canvas().nativeElement, {
          type: 'radar',
          data: { labels, datasets },
          options: {
            maintainAspectRatio: false,
            layout: { padding: narrow ? 4 : 16 },
            plugins: { legend },
            scales: {
              r: {
                min: 1,
                max: 5,
                ticks: {
                  stepSize: 1,
                  color: colors.text,
                  backdropColor: 'transparent',
                  font: { ...font, size: 10 },
                },
                grid: { color: colors.grid },
                angleLines: { color: colors.grid },
                pointLabels: { color: colors.text, font: { ...font, size: narrow ? 11 : 12 } },
              },
            },
          },
        })
      : new Chart(this.canvas().nativeElement, {
          type: 'bar',
          data: { labels, datasets },
          options: {
            indexAxis: 'y',
            maintainAspectRatio: false,
            plugins: { legend },
            scales: {
              x: {
                min: 0,
                max: 5,
                ticks: { stepSize: 1, color: colors.text },
                grid: { color: colors.grid },
              },
              y: {
                ticks: { color: colors.text, font: { ...font, size: 13 } },
                grid: { display: false },
              },
            },
          },
        });
  }

  private resolve(variable: string): string {
    const probe = document.createElement('span');
    probe.style.color = `var(${variable})`;
    this.host.nativeElement.appendChild(probe);
    const color = getComputedStyle(probe).color;
    probe.remove();
    return color;
  }
}

function wrapLabel(name: string, max = 14): string | string[] {
  if (name.length <= max || !name.includes(' ')) return name;
  const lines: string[] = [];
  for (const word of name.split(' ')) {
    const last = lines.at(-1);
    if (last && (last + ' ' + word).length <= max) lines[lines.length - 1] = `${last} ${word}`;
    else lines.push(word);
  }
  return lines;
}

function alpha(color: string, value: number): string {
  const match = color.match(/[\d.]+/g);
  if (!match || match.length < 3) return color;
  const [r, g, b] = match;
  return `rgba(${r}, ${g}, ${b}, ${value})`;
}
