import { Component, input } from '@angular/core';

@Component({
  selector: 'cruce-icon',
  template: `<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.7" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">@for (path of paths[name()] || paths['home']; track $index) { <path [attr.d]="path" /> }</svg>`,
  styles: [':host{display:inline-flex;flex-shrink:0;width:1.2rem;height:1.2rem;vertical-align:middle}svg{width:100%;height:100%}']
})
export class Icon {
  readonly name = input('home');
  protected readonly paths: Record<string, string[]> = {
    home: ['m3 10 9-7 9 7v10H3Z', 'M9 20v-7h6v7'],
    search: ['M20 20l-5-5', 'M17 10a7 7 0 1 1-14 0 7 7 0 0 1 14 0'],
    plus: ['M12 5v14M5 12h14'],
    file: ['M14 3H5v18h14V8Z', 'M14 3v5h5M8 12h8M8 16h5'],
    message: ['M21 4H3v13h5l4 4 4-4h5Z', 'M7 9h10M7 13h6'],
    user: ['M16 7a4 4 0 1 1-8 0 4 4 0 0 1 8 0', 'M4 21v-2a8 8 0 0 1 16 0v2'],
    users: ['M15 7a4 4 0 1 1-8 0 4 4 0 0 1 8 0', 'M3 21v-2a8 8 0 0 1 16 0v2M17 3a4 4 0 0 1 0 8M21 21v-3a6 6 0 0 0-2-4'],
    shield: ['m12 3 8 3v6c0 5-8 9-8 9s-8-4-8-9V6Z', 'm8 12 3 3 5-6'],
    tag: ['M3 3h9l9 9-9 9-9-9Z', 'M7 7h.01'],
    folder: ['M3 6h7l2 3h9v12H3Z'],
    flag: ['M4 22V3h15l-3 5 3 5H4'],
    key: ['M15 14a6 6 0 1 0-5-5L3 16v5h5v-3h3l4-4'],
    clock: ['M21 12a9 9 0 1 1-18 0 9 9 0 0 1 18 0', 'M12 7v5l3 2'],
    grid: ['M3 3h7v7H3ZM14 3h7v7h-7ZM3 14h7v7H3ZM14 14h7v7h-7Z'],
    list: ['M8 6h13M8 12h13M8 18h13M3 6h.01M3 12h.01M3 18h.01'],
    sun: ['M16 12a4 4 0 1 1-8 0 4 4 0 0 1 8 0', 'M12 2v2M12 20v2M2 12h2M20 12h2M5 5l1 1M18 18l1 1M5 19l1-1M18 6l1-1'],
    moon: ['M21 13a9 9 0 0 1-10-10A9 9 0 1 0 21 13Z'],
    arrow: ['M4 12h16m-6-6 6 6-6 6'],
    pin: ['M19 10c0 5-7 11-7 11S5 15 5 10a7 7 0 1 1 14 0', 'M14 10a2 2 0 1 1-4 0 2 2 0 0 1 4 0'],
    logout: ['M10 3H3v18h7M9 12h12m-4-4 4 4-4 4'],
    check: ['m5 12 4 4L19 6'],
    menu: ['M3 6h18M3 12h18M3 18h18']
  };
}
