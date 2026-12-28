import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, effect, inject, output, signal } from '@angular/core';
import { FormsModule, ReactiveFormsModule } from '@angular/forms';
import {
  CreateSpraywallProblemCommand,
  SpraywallProblemsService,
  SpraywallsService,
  UpdateSpraywallProblemCommand
} from '@api-net/index';
import { SpraywallSaveData } from './spraywall-save-data.interface';
import { CloseModalEvent } from '../../core/modal/modal/close-modal-event';
import { IModal } from '../../core/modal/modal/modal.interface';
import { ToastService } from '../../core/toast-container/toast.service';
import { Icon } from '../../core/icon/icon';
import { disabled, form, FormField } from '@angular/forms/signals';
import { FontGrade } from '../../core/enums/font-grade.enum';

interface ISpraywallForm {
  name: string;
  description: string;
  fontGrade: string;
  isCircuit: boolean;
  noMatch: boolean;
  freeFeet: boolean;
  isWip: boolean;
  version?: number;
}

const nameAdjectives: readonly string[] = [
  'balanced',
  'burly',
  'crimpy',
  'crunchy',
  'delicate',
  'dynamic',
  'flowy',
  'juggy',
  'pinchy',
  'powerful',
  'pumpy',
  'reachy',
  'slabby',
  'slippery',
  'slopey',
  'spicy',
  'steep',
  'squeezy',
  'technical',
  'tensiony',
  'tricky',
  'wobbly',
  'wild'
];

const nameNouns: readonly string[] = [
  'crimp',
  'crux',
  'dihedral',
  'dropknee',
  'dyno',
  'flag',
  'gaston',
  'heelhook',
  'jug',
  'ledge',
  'lockoff',
  'mantle',
  'pinch',
  'pocket',
  'roof',
  'sidepull',
  'slab',
  'sloper',
  'smear',
  'toehook',
  'traverse',
  'undercling',
  'volume'
];

@Component({
  selector: 'app-spraywall-save-dialog',
  imports: [CommonModule, FormsModule, ReactiveFormsModule, Icon, FormField],
  templateUrl: './spraywall-save-dialog.html',
  styleUrl: './spraywall-save-dialog.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class SpraywallSaveDialog implements IModal {
  private spraywallsService = inject(SpraywallsService);
  private spraywallProblemsService = inject(SpraywallProblemsService);
  private toastService = inject(ToastService);
  private isDisabled = signal<boolean>(false);
  private saveModel = signal<ISpraywallForm>({
    name: '',
    description: '',
    fontGrade: '',
    isCircuit: false,
    noMatch: false,
    freeFeet: false,
    isWip: false,
    version: undefined
  });

  public closeModal = output<CloseModalEvent>();

  public canCloseWithoutPermission = true;
  public isLoading = false;
  public fontGrade = FontGrade;
  public saveForm = form(this.saveModel, (schemaPath) => {
    disabled(schemaPath.name, { when: () => this.isDisabled() });
    disabled(schemaPath.description, { when: () => this.isDisabled() });
    disabled(schemaPath.fontGrade, { when: () => this.isDisabled() });
    disabled(schemaPath.isCircuit, { when: () => this.isDisabled() });
    disabled(schemaPath.noMatch, { when: () => this.isDisabled() });
    disabled(schemaPath.freeFeet, { when: () => this.isDisabled() });
    disabled(schemaPath.isWip, { when: () => this.isDisabled() });
  });
  private imageData?: string;
  private spraywallId = '';
  private problemId = '';

  public constructor() {
    effect(() => {
      this.canCloseWithoutPermission = !this.saveForm().dirty();
    });
  }

  public initialize(data: SpraywallSaveData): void {
    this.imageData = data.imageData;
    this.spraywallId = data.spraywallId;
    this.problemId = data.existingId ?? '';
    this.saveModel.set({
      name: data.name || (this.problemId ? '' : this.generateSuggestedName()),
      description: data.description ?? '',
      fontGrade: data.fontGrade?.toString() ?? '',
      isCircuit: data.isCircuit ?? false,
      noMatch: data.noMatch ?? false,
      freeFeet: data.freeFeet ?? false,
      isWip: data.isWip ?? false,
      version: data.version
    });
  }

  public suggestName(): void {
    this.saveModel.update((current: ISpraywallForm) => ({
      ...current,
      name: this.generateSuggestedName()
    }));
  }

  public onSubmit(): void {
    if (this.isNameMissing()) {
      return;
    }

    this.isLoading = true;
    this.isDisabled.set(true);

    if (this.problemId) {
      const update: UpdateSpraywallProblemCommand = {
        name: this.saveModel().name,
        description: this.saveModel().description || undefined,
        image: this.imageData!,
        fontGrade: this.saveModel().fontGrade ? Number(this.saveModel().fontGrade) : undefined,
        isCircuit: this.saveModel().isCircuit,
        noMatch: this.saveModel().noMatch,
        freeFeet: this.saveModel().freeFeet,
        isWip: this.saveModel().isWip,
        version: this.saveModel().version
      };
      this.spraywallProblemsService.updateProblem(this.problemId, update).subscribe({
        next: (problem) => {
          this.isLoading = false;
          this.canCloseWithoutPermission = true;
          this.toastService.showSuccess('Updated Successfully', 'You have successfully updated the spraywall.');
          this.closeModal.emit({ closeType: 0, data: { routeId: problem.id } });
        },
        error: () => {
          this.isLoading = false;
          this.isDisabled.set(false);
          this.canCloseWithoutPermission = false;
        }
      });
    } else {
      const postRegisterRequest: CreateSpraywallProblemCommand = {
        name: this.saveModel().name,
        description: this.saveModel().description || undefined,
        image: this.imageData!,
        fontGrade: this.saveModel().fontGrade ? Number(this.saveModel().fontGrade) : undefined,
        isCircuit: this.saveModel().isCircuit,
        noMatch: this.saveModel().noMatch,
        freeFeet: this.saveModel().freeFeet,
        isWip: this.saveModel().isWip
      };

      this.spraywallsService.createSpraywallProblem(this.spraywallId, postRegisterRequest).subscribe({
        next: (problem) => {
          this.isLoading = false;
          this.canCloseWithoutPermission = true;
          this.closeModal.emit({ closeType: 0, data: { routeId: problem.id } });
          this.toastService.showSuccess('Saved Successfully', 'You have successfully saved the spraywall.');
        },
        error: () => {
          this.isLoading = false;
          this.isDisabled.set(false);
          this.canCloseWithoutPermission = false;
        }
      });
    }
  }

  public isNameMissing(): boolean {
    return !this.saveModel().name.trim();
  }

  private generateSuggestedName(): string {
    const words: string[] = [this.pickRandomWord(nameAdjectives)];
    if (Math.random() < 0.5) {
      let secondAdjective: string = this.pickRandomWord(nameAdjectives);
      while (secondAdjective === words[0]) {
        secondAdjective = this.pickRandomWord(nameAdjectives);
      }
      words.push(secondAdjective);
    }
    words.push(this.pickRandomWord(nameNouns));
    return words.join('-');
  }

  private pickRandomWord(words: readonly string[]): string {
    const word: string | undefined = words[Math.floor(Math.random() * words.length)];
    if (word === undefined) {
      throw new Error('Cannot pick a word from an empty list');
    }
    return word;
  }
}
