import { Component, input } from '@angular/core';
import { InteractiveMapLineData } from './interactive-map-line-data';

@Component({
  selector: 'app-interactive-map-legend',
  imports: [],
  templateUrl: './interactive-map-legend.html',
  styleUrl: './interactive-map-legend.scss'
})
export class InteractiveMapLegend {
  public lines = input.required<InteractiveMapLineData[]>();
}

