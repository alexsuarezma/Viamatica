import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import {
  ApexAxisChartSeries,
  ApexChart,
  ApexDataLabels,
  ApexGrid,
  ApexLegend,
  ApexPlotOptions,
  ApexTooltip,
  ApexXAxis,
  ApexYAxis,
  NgApexchartsModule
} from 'ng-apexcharts';

/** Serie de un gráfico de ejes: nombre ya localizado y un valor por categoría. */
export interface VmChartSeries {
  name: string;
  data: number[];
}

export type VmChartType = 'bar' | 'line' | 'area';

/** Paleta del design system para gráficos (los valores van a JS, por eso no se leen de los tokens SASS). */
export const VM_CHART_COLORS = {
  primary: '#1F5FD1',
  primarySoft: '#BFD3F5',
  accent: '#5EEAD4'
} as const;

const FONT_FAMILY = 'Inter, Helvetica, sans-serif';
const LABEL_COLOR = '#78829D';
const GRID_COLOR = '#F1F1F4';

/**
 * Wrapper de ng-apexcharts con el estilo del design system (Inter, sin barra de herramientas, leyenda arriba).
 * Zoneless: las opciones son `computed()` de los inputs; apexcharts no actualiza estado de Angular,
 * así que no hace falta `markForCheck()`. El `aria-label` describe el gráfico; la pantalla debe ofrecer
 * además una tabla equivalente.
 */
@Component({
  selector: 'vm-chart',
  standalone: true,
  imports: [NgApexchartsModule],
  templateUrl: './vm-chart.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class VmChartComponent {
  readonly type = input<VmChartType>('bar');
  readonly series = input<VmChartSeries[]>([]);
  readonly categories = input<string[]>([]);
  readonly height = input<number>(300);
  /** Barras horizontales (sólo `type = bar`). */
  readonly horizontal = input(false);
  /** Un color por serie; por defecto el primario. */
  readonly colors = input<string[]>([VM_CHART_COLORS.primary]);
  /** Descripción accesible del gráfico (ya localizada). */
  readonly ariaLabel = input<string>('');

  readonly chart = computed<ApexChart>(() => ({
    type: this.type(),
    height: this.height(),
    fontFamily: FONT_FAMILY,
    toolbar: { show: false },
    zoom: { enabled: false },
    animations: { enabled: false }
  }));

  readonly apexSeries = computed<ApexAxisChartSeries>(() => this.series().map((s) => ({ name: s.name, data: [...s.data] })));

  readonly xaxis = computed<ApexXAxis>(() => ({
    categories: [...this.categories()],
    axisBorder: { show: false },
    axisTicks: { show: false },
    labels: { style: { colors: LABEL_COLOR, fontSize: '12px' } }
  }));

  readonly yaxis: ApexYAxis = {
    labels: { style: { colors: LABEL_COLOR, fontSize: '12px' } }
  };

  readonly plotOptions = computed<ApexPlotOptions>(() => ({
    bar: {
      horizontal: this.horizontal(),
      borderRadius: 4,
      columnWidth: '55%',
      barHeight: '60%'
    }
  }));

  readonly dataLabels: ApexDataLabels = { enabled: false };
  readonly legend: ApexLegend = { show: true, position: 'top', horizontalAlign: 'left', fontSize: '13px' };
  readonly grid: ApexGrid = { borderColor: GRID_COLOR, strokeDashArray: 4 };
  // apexcharts no admite tooltip compartido en barras horizontales
  readonly tooltip = computed<ApexTooltip>(() => (this.horizontal() ? { shared: false } : { shared: true, intersect: false }));
}
