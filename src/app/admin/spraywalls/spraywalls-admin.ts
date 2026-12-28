import { Component, computed, inject, OnInit, signal, viewChild } from '@angular/core';
import { RouterLink } from '@angular/router';
import { SpraywallDto, SpraywallsService } from '@api-net/index';
import { CloseModalEvent } from '../../core/modal/modal/close-modal-event';
import { Modal } from '../../core/modal/modal/modal';
import { ModalService } from '../../core/modal/modal.service';
import { ToastService } from '../../core/toast-container/toast.service';
import { SpraywallEditorDialog } from './spraywall-editor-dialog';

@Component({
  selector: 'app-spraywalls-admin',
  imports: [Modal, RouterLink],
  templateUrl: './spraywalls-admin.html',
  styleUrl: './spraywalls-admin.scss'
})
export class SpraywallsAdmin implements OnInit {
  private editorModal = viewChild.required<Modal>('editorModal');

  private spraywallsService = inject(SpraywallsService);
  private toastService = inject(ToastService);
  private modalService = inject(ModalService);

  public spraywalls = signal<SpraywallDto[]>([]);
  public search = signal('');
  public isLoading = signal(true);
  public filteredSpraywalls = computed(() => {
    const search = this.search().trim().toLocaleLowerCase();
    return search.length === 0
      ? this.spraywalls()
      : this.spraywalls().filter((spraywall) => spraywall.name.toLocaleLowerCase().includes(search));
  });

  public ngOnInit(): void {
    this.loadSpraywalls();
  }

  public onSearch(event: Event): void {
    this.search.set((event.target as HTMLInputElement).value);
  }

  public openCreateDialog(): void {
    const dialog = this.modalService.open(this.editorModal().id, SpraywallEditorDialog);
    if (dialog !== undefined && typeof dialog.initialize === 'function') {
      dialog.initialize({});
    }
  }

  public onEditorClosed(event: CloseModalEvent): void {
    if (event.closeType === 0) {
      this.loadSpraywalls();
    }
  }

  private loadSpraywalls(): void {
    this.isLoading.set(true);
    this.spraywallsService.getSpraywalls().subscribe({
      next: (spraywalls: SpraywallDto[]) => {
        this.spraywalls.set(spraywalls);
        this.isLoading.set(false);
      },
      error: () => {
        this.isLoading.set(false);
        this.toastService.showDanger('Unable to load spraywalls', 'Try refreshing the page.');
      }
    });
  }
}
