import { Component, computed, input, signal } from '@angular/core';
import { NgClass } from '@angular/common';
import { InteractiveMapLineData } from './interactive-map-line-data';
import { FontGrade } from '../../../../core/enums/font-grade.enum';

export interface EnhancedInteractiveMapLineData extends InteractiveMapLineData {
  highlightedShade?: -2 | -1 | 0 | 1 | 2;
}

@Component({
  selector: 'app-interactive-map-legend',
  imports: [NgClass],
  templateUrl: './interactive-map-legend.html',
  styleUrl: './interactive-map-legend.scss'
})
export class InteractiveMapLegend {
  public lines = input.required<InteractiveMapLineData[]>();
  public enhancedLines = computed((): EnhancedInteractiveMapLineData[] => {
    const lines = this.lines();
    const selectedLineId = this.currentlySelectedLineId();
    const grades: FontGrade[] = Object.values(FontGrade);
    const gradeFamilies: string[] = [...new Set(grades.map((grade: FontGrade): string => this.getGradeFamily(grade)))];
    const selectedGrade = lines.find((line: InteractiveMapLineData): boolean => line.id === selectedLineId)?.grade;
    const selectedFamily = selectedGrade == null ? undefined : this.getGradeFamily(selectedGrade);
    const selectedFamilyIndex = selectedFamily == null ? -1 : gradeFamilies.indexOf(selectedFamily);

    return lines.map((line: InteractiveMapLineData): EnhancedInteractiveMapLineData => {
      const lineFamilyIndex = line.grade == null ? -1 : gradeFamilies.indexOf(this.getGradeFamily(line.grade));
      const gradeDistance = lineFamilyIndex - selectedFamilyIndex;

      return {
        ...line,
        highlightedShade:
          selectedFamilyIndex < 0 || lineFamilyIndex < 0 || ![-2, -1, 0, 1, 2].includes(gradeDistance)
            ? undefined
            : (gradeDistance as -2 | -1 | 0 | 1 | 2)
      };
    });
  });
  public currentlySelectedLineId = signal<string | null>(null);

  public setHighlightedLine(lineId?: string): void {
    this.currentlySelectedLineId.set(lineId ?? null);
  }

  private getGradeFamily(grade: string): string {
    return grade.replace(/[+-]$/, '');
  }
}
