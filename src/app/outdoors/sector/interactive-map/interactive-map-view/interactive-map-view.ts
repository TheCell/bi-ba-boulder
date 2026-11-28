import {
  afterNextRender,
  afterRenderEffect,
  Component,
  DestroyRef,
  ElementRef,
  inject,
  signal,
  Signal,
  viewChild,
  WritableSignal
} from '@angular/core';
import * as d3 from 'd3';
import { ToastService } from '../../../../core/toast-container/toast.service';
import GeoJSON from 'geojson';

interface MapTile {
  x: number;
  y: number;
}

@Component({
  selector: 'app-interactive-map-view',
  imports: [],
  templateUrl: './interactive-map-view.html',
  styleUrl: './interactive-map-view.scss'
})
export class InteractiveMapView {
  private readonly mapElement: Signal<ElementRef<SVGSVGElement>> = viewChild.required<ElementRef<SVGSVGElement>>('map');
  private toastService = inject(ToastService);
  private readonly destroyRef: DestroyRef = inject(DestroyRef);

  public readonly boulderShapes: Signal<GeoJSON.Feature<GeoJSON.Polygon>[]> = signal<
    GeoJSON.Feature<GeoJSON.Polygon>[]
  >([]);
  public readonly width: WritableSignal<number> = signal<number>(600);
  public readonly height: WritableSignal<number> = signal<number>(600);

  private readonly center: [number, number] = [7.667754, 46.53217];
  private readonly zoom: number = 18;
  private readonly tileSize: number = 256;
  private readonly boulderShadeColor: string = '#bebebe';
  private readonly boulderStrokeColor: string = '#a3a3a3';

  constructor() {
    this.addBoulders();
    afterRenderEffect((): void => this.drawMap());
    afterNextRender((): void => {
      const observer: ResizeObserver = new ResizeObserver((entries: ResizeObserverEntry[]): void => {
        for (const entry of entries) {
          if (entry.contentRect.width > 0 && entry.contentRect.height > 0) {
            this.width.set(entry.contentRect.width);
            this.height.set(entry.contentRect.height);
          }
        }
      });
      observer.observe(this.mapElement().nativeElement);
      this.destroyRef.onDestroy((): void => observer.disconnect());
    });
  }

  private addBoulders(): void {
    const testShape: GeoJSON.Feature<GeoJSON.Polygon> = {
      type: 'Feature',
      properties: {},
      geometry: {
        type: 'Polygon',
        coordinates: [
          [
            [7.667744, 46.532],
            [7.667744, 46.5322],
            [7.6678, 46.5322],
            [7.668, 46.53216],
            [7.667744, 46.53216]
          ]
        ]
      }
    };

    this.boulderShapes().push(testShape);
  }

  private drawMap(): void {
    const width: number = this.width();
    const height: number = this.height();
    const svg: d3.Selection<SVGSVGElement, unknown, null, undefined> = d3.select(this.mapElement().nativeElement);
    const tileCount: number = 2 ** this.zoom;
    const worldSize: number = this.tileSize * tileCount;
    const projection: d3.GeoProjection = d3
      .geoMercator()
      .center(this.center)
      .scale(worldSize / (2 * Math.PI))
      .translate([width / 2, height / 2]);
    const worldCenter: [number, number] | null = projection([0, 0]);

    if (worldCenter === null) {
      this.toastService.showDanger('Error', 'Unable to project the map tile origin.');
      throw new Error('Unable to project the map tile origin.');
    }

    const left: number = worldCenter[0] - worldSize / 2;
    const top: number = worldCenter[1] - worldSize / 2;
    const firstX: number = Math.max(0, Math.floor(-left / this.tileSize));
    const firstY: number = Math.max(0, Math.floor(-top / this.tileSize));
    const lastX: number = Math.min(tileCount - 1, Math.ceil((width - left) / this.tileSize) - 1);
    const lastY: number = Math.min(tileCount - 1, Math.ceil((height - top) / this.tileSize) - 1);
    const tiles: MapTile[] = [];

    for (let y: number = firstY; y <= lastY; y++) {
      for (let x: number = firstX; x <= lastX; x++) {
        tiles.push({ x, y });
      }
    }

    svg
      .select<SVGGElement>('g.tiles')
      .selectAll<SVGImageElement, MapTile>('image')
      .data(tiles, (tile: MapTile): string => `${tile.x}/${tile.y}`)
      .join('image')
      .attr('x', (tile: MapTile): number => left + tile.x * this.tileSize)
      .attr('y', (tile: MapTile): number => top + tile.y * this.tileSize)
      .attr('width', this.tileSize)
      .attr('height', this.tileSize)
      .attr('href', (tile: MapTile): string => `https://tile.openstreetmap.org/${this.zoom}/${tile.x}/${tile.y}.png`);

    const path: d3.GeoPath = d3.geoPath(projection);

    svg
      .select<SVGGElement>('g.boulders')
      .selectAll<SVGPathElement, GeoJSON.Feature<GeoJSON.Polygon>>('path')
      .data(this.boulderShapes())
      .join('path')
      .attr('d', path)
      .attr('fill', this.boulderShadeColor)
      .attr('fill-opacity', 0.4)
      .attr('stroke', this.boulderStrokeColor)
      .attr('stroke-width', 2)
      .attr('vector-effect', 'non-scaling-stroke');
  }
}
