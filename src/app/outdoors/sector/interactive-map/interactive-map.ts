import { Component, computed, input } from '@angular/core';
import { InteractiveMapLegend } from './interactive-map-legend/interactive-map-legend';
import { InteractiveMapView } from './interactive-map-view/interactive-map-view';
import { InteractiveMapLineData } from './interactive-map-legend/interactive-map-line-data';
import { BlocDto, InteractiveMapLineDto } from '@api-net/index';
import { FontGrade } from '../../../core/enums/font-grade.enum';

@Component({
  selector: 'app-interactive-map',
  imports: [InteractiveMapLegend, InteractiveMapView],
  templateUrl: './interactive-map.html',
  styleUrl: './interactive-map.scss'
})
export class InteractiveMap {
  public blocs = input.required<BlocDto[]>();
  public lines = input.required<InteractiveMapLineDto[]>();

  public mapLines = computed(() => {
    const interactiveMapLines: InteractiveMapLineData[] = [];
    const lines = this.lines();

    for (const grade of Object.values(FontGrade)) {
      interactiveMapLines.push({
        id: `grade-${grade}`,
        name: grade,
        grade: grade
      });
    }

    interactiveMapLines.push({
      id: `grade-undefined`,
      name: 'Undefined',
      grade: undefined
    });
    for (const line of lines) {
      const grade = line.fontGrade != null ? Object.values(FontGrade)[line.fontGrade] : undefined;
      interactiveMapLines.push({
        id: line.id,
        name: '' + line.name,
        grade: grade
      });
    }
    for (const line of lines) {
      const grade = line.fontGrade != null ? Object.values(FontGrade)[line.fontGrade] : undefined;
      interactiveMapLines.push({
        id: line.id,
        name: '' + line.name,
        grade: grade
      });
    }
    return interactiveMapLines;
  });
}

