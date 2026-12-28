import { Component, effect, inject, output, signal } from '@angular/core';
import { disabled, form, FormField, required } from '@angular/forms/signals';
import { CreateSpraywallCommand, SpraywallDto, SpraywallsService } from '@api-net/index';
import { CloseModalEvent } from '../../core/modal/modal/close-modal-event';
import { IModal } from '../../core/modal/modal/modal.interface';
import { ToastService } from '../../core/toast-container/toast.service';

interface SpraywallFormModel {
  name: string;
  description: string;
  previewImageUri: string;
  uvMap: string;
  spraywallModel: string;
}

@Component({
  selector: 'app-spraywall-editor-dialog',
  imports: [FormField],
  templateUrl: './spraywall-editor-dialog.html',
  styleUrl: './spraywall-editor-dialog.scss'
})
export class SpraywallEditorDialog implements IModal {
  private spraywallsService = inject(SpraywallsService);
  private toastService = inject(ToastService);

  private isDisabled = signal(false);
  private formModel = signal<SpraywallFormModel>({
    name: '',
    description: '',
    previewImageUri: '',
    uvMap: '',
    spraywallModel: ''
  });

  public closeModal = output<CloseModalEvent>();
  public canCloseWithoutPermission = true;
  public isLoading = signal(false);
  public spraywallForm = form(this.formModel, (schemaPath) => {
    disabled(schemaPath.name, { when: () => this.isDisabled() });
    disabled(schemaPath.description, { when: () => this.isDisabled() });
    disabled(schemaPath.previewImageUri, { when: () => this.isDisabled() });
    disabled(schemaPath.uvMap, { when: () => this.isDisabled() });
    disabled(schemaPath.spraywallModel, { when: () => this.isDisabled() });
    required(schemaPath.name);
    required(schemaPath.uvMap);
    required(schemaPath.spraywallModel);
  });

  public constructor() {
    effect(() => {
      this.canCloseWithoutPermission = !this.spraywallForm().dirty();
    });
  }

  public initialize(_data: object): void {
    this.isDisabled.set(false);
    this.formModel.set({
      name: '',
      description: '',
      previewImageUri: '',
      uvMap: '',
      spraywallModel: ''
    });
    this.canCloseWithoutPermission = true;
  }

  public onSubmit(): void {
    if (this.spraywallForm().invalid()) {
      return;
    }

    this.isDisabled.set(true);
    this.isLoading.set(true);

    const model = this.formModel();
    const command: CreateSpraywallCommand = {
      name: model.name,
      description: model.description || undefined,
      previewImageUri: model.previewImageUri || undefined,
      uvMap: model.uvMap,
      spraywallModel: model.spraywallModel
    };

    this.spraywallsService.createSpraywall(command).subscribe({
      next: (spraywall: SpraywallDto) => {
        this.isLoading.set(false);
        this.canCloseWithoutPermission = true;
        this.toastService.showSuccess('Spraywall created', `“${spraywall.name}” was created successfully.`);
        this.closeModal.emit({ closeType: 0, data: spraywall });
      },
      error: () => {
        this.isDisabled.set(false);
        this.isLoading.set(false);
        this.canCloseWithoutPermission = false;
      }
    });
  }
}
