import { Component, input, inject, signal, OnInit } from '@angular/core';
import { HttpClient, HttpErrorResponse, HttpHeaders, HttpParams } from '@angular/common/http';
import { FormsModule } from '@angular/forms';
import { DatePipe } from '@angular/common';
import { Observable } from 'rxjs';
import { Icon } from './icon';

interface Profile {
  id: string; issuer: string; subject: string; name: string; professionalRole: string;
  organization: string; jobTitle: string; specialties: string; location: string;
  professionalUrl: string; contact: string; evidenceUrl: string; verification: string;
  verificationNote: string; suspended: boolean;
}
interface Me { profile: Profile; permissions: string[] }
interface Category { id: string; name: string; parentId: string | null; active: boolean }
interface Tag { id: string; name: string; slug: string; active: boolean; usage?: number }
interface Post {
  id: string; authorId: string; kind: string; title: string; type: string; summary: string; description: string;
  offer: string; speaker: string; section: string; location: string; modality: string;
  eventAt: string | null; deadline: string; categoryId: string; tags: string;
  contact: string; supportUrl: string; status: string; moderationNote: string; version: number;
}
interface PostRow extends Post { author: string; category: string; organization: string }
interface FileItem { id: string; name: string; size: number }
interface Detail { publication: Post; status: string; author: { id: string; name: string; organization: string; verification: string }; attachments: FileItem[] }
interface Proposal { id: string; publicationId: string; offer: string; justification: string; availability: string; contact: string; supportUrl: string; createdAt: string }
interface ProposalRow { proposal: Proposal; title: string; status: string; author: string; authorId: string }
interface MemberRow extends Profile { roles: string[] }
interface ReportRow { id: string; publicationId: string; reason: string; status: string; note: string }
interface AuditRow { id: string; action: string; target: string; note: string; createdAt: string }
interface Role { code: string; name: string; permissions: string[] }
interface RoleCatalog { roles: Role[]; permissions: string[] }
interface Page<T> { items: T[]; total: number; page: number }

@Component({
  selector: 'cruce-dashboard',
  imports: [FormsModule, DatePipe, Icon],
  templateUrl: './dashboard.html'
})
export class Dashboard implements OnInit {
  readonly token = input.required<string>();
  private readonly http = inject(HttpClient);
  protected readonly me = signal<Me | null>(null);
  protected readonly screen = signal('home');
  protected readonly busy = signal(false);
  protected readonly error = signal('');
  protected readonly notice = signal('');
  protected readonly categories = signal<Category[]>([]);
  protected readonly tags = signal<Tag[]>([]);
  protected readonly overview = signal({ own: 0, available: 0, proposals: 0, pending: 0, members: 0, reports: 0 });
  protected readonly viewMode = signal(this.readPreference('cruce-view') === 'list' ? 'list' : 'grid');
  protected readonly publicationPageSize = signal(12);
  protected readonly mobileMenu = signal(false);
  protected tagForm = { id: '', name: '', active: true };
  protected readonly navIcons: Record<string, string> = { home: 'home', discover: 'search', publish: 'plus', own: 'file', proposals: 'message', profile: 'user', members: 'users', moderation: 'shield', reports: 'flag', categories: 'folder', tags: 'tag', roles: 'key', audit: 'clock' };
  protected readonly posts = signal<PostRow[]>([]);
  protected readonly detail = signal<Detail | null>(null);
  protected readonly proposals = signal<ProposalRow[]>([]);
  protected readonly members = signal<MemberRow[]>([]);
  protected readonly reports = signal<ReportRow[]>([]);
  protected readonly audits = signal<AuditRow[]>([]);
  protected readonly roles = signal<RoleCatalog>({ roles: [], permissions: [] });
  protected readonly files = signal<FileItem[]>([]);
  protected readonly publicProfile = signal<Partial<Profile> | null>(null);
  protected readonly storageReady = signal(false);
  protected readonly total = signal(0);
  protected readonly page = signal(1);
  protected readonly preview = signal(false);
  protected readonly confirmClose = signal(false);
  protected readonly showReport = signal(false);
  protected readonly showProfessionalForm = signal(false);
  protected readonly selectedMember = signal<MemberRow | null>(null);
  protected profileForm = this.emptyProfile();
  protected postForm = this.emptyPost();
  protected proposalForm = { offer: '', justification: '', availability: '', contact: '', supportUrl: '' };
  protected filters = { q: '', category: '', type: '', location: '', tag: '', section: '', date: '', status: '' };
  protected reportReason = '';
  protected reviewNote = '';
  protected reviewStatus = 'verified';
  protected selectedReport: ReportRow | null = null;
  protected categoryForm = { id: '', name: '', parentId: '', active: true };
  protected roleForm: Role = { code: '', name: '', permissions: [] };
  protected memberRoles: string[] = [];
  protected memberSuspended = false;
  protected readonly opportunityTypes = ['Entrevista', 'Nota o comunicado', 'Evento o convocatoria', 'Oportunidad de cobertura'];
  protected readonly requestTypes = ['Vocero o especialista', 'Información o datos', 'Estudio o investigación', 'Testimonio o caso', 'Entrevista o fuente', 'Otro'];
  protected readonly labels: Record<string, string> = {
    pr: 'Profesional PR', journalist: 'Periodista', draft: 'Borrador', pending: 'Pendiente de revisión',
    active: 'Activa', expired: 'Vencida', closed: 'Cerrada', resolved: 'Resuelta',
    rejected: 'Rechazada', withdrawn: 'Retirada', verified: 'Verificado', 'additional-info': 'Información adicional',
    'not-approved': 'No aprobado', received: 'Recibido', reviewing: 'En revisión'
  };

  ngOnInit(): void { this.reloadMe(); }
  private headers(): HttpHeaders { return new HttpHeaders({ 'X-CSRF-TOKEN': this.token() }); }
  private run<T>(request: Observable<T>, done: (value: T) => void): void {
    this.busy.set(true); this.error.set(''); this.notice.set('');
    request.subscribe({
      next: value => { this.busy.set(false); done(value); },
      error: (e: HttpErrorResponse) => {
        this.busy.set(false);
        this.error.set(e.status === 401 ? 'La sesión caducó. Recarga e inicia sesión.' : e.error?.detail || 'No se pudo completar la operación.');
      }
    });
  }
  protected can(permission: string): boolean { return this.me()?.permissions.includes(permission) ?? false; }
  protected hasAdministration(): boolean {
    return ['profiles.verify', 'content.moderate', 'reports.manage', 'categories.manage', 'tags.manage', 'users.manage', 'audit.read']
      .some(permission => this.can(permission));
  }
  protected label(value: string): string { return this.labels[value] || value; }
  protected isJournalist(): boolean { return this.me()?.profile.professionalRole === 'journalist'; }
  protected editable(post: Post): boolean { return post.status === 'draft' || post.status === 'rejected'; }
  protected ownPost(): boolean { return this.detail()?.publication.authorId === this.me()?.profile.id; }
  protected reloadMe(): void {
    this.run(this.http.get<Me>('/api/me'), me => {
      this.me.set(me);
      this.profileForm = { ...me.profile, role: me.profile.professionalRole };
      if (!me.profile.professionalRole && !this.hasAdministration()) this.screen.set('profile');
      this.http.get<Category[]>('/api/categories').subscribe(c => this.categories.set(c));
      this.http.get<Tag[]>('/api/tags').subscribe({ next: tags => this.tags.set(tags), error: () => this.error.set('No se pudieron cargar las etiquetas.') });
      this.loadOverview();
      this.http.get<{ configured: boolean }>('/api/files/status').subscribe(s => this.storageReady.set(s.configured));
    });
  }
  protected navigate(screen: string): void {
    this.mobileMenu.set(false);
    this.screen.set(screen); this.error.set(''); this.notice.set(''); this.page.set(1);
    this.confirmClose.set(false); this.preview.set(false); this.showReport.set(false); this.selectedMember.set(null);
    if (screen === 'discover' || screen === 'own') { this.filters = { q: '', category: '', type: '', location: '', tag: '', section: '', date: '', status: '' }; this.loadPosts(); }
    if (screen === 'publish') this.postForm = this.emptyPost();
    if (screen === 'proposals') this.loadProposals();
    if (screen === 'members') this.loadMembers();
    if (screen === 'moderation') this.loadModeration();
    if (screen === 'reports') this.loadReports();
    if (screen === 'audit') this.loadAudit();
    if (screen === 'categories') this.loadCategories(true);
    if (screen === 'roles') this.loadRoles();
    if (screen === 'tags') this.loadTags(true);
    if (screen === 'home') this.loadOverview();
  }
  protected saveProfile(): void {
    this.run(this.http.put<Me>('/api/me', this.profileForm, { headers: this.headers() }), me => {
      this.me.set(me); this.profileForm = { ...me.profile, role: me.profile.professionalRole };
      this.notice.set('Perfil guardado.');
    });
  }
  protected loadPosts(): void {
    const params = new HttpParams({ fromObject: { ...this.filters, mode: this.screen() === 'own' ? 'own' : 'discover', page: this.page(), pageSize: this.publicationPageSize() } });
    this.run(this.http.get<Page<PostRow>>('/api/publications', { params }), result => { this.posts.set(result.items); this.total.set(result.total); });
  }
  private loadOverview(): void {
    this.http.get<ReturnType<typeof this.overview>>('/api/overview').subscribe({ next: value => this.overview.set(value), error: () => {} });
  }
  private readPreference(key: string): string | null { try { return localStorage.getItem(key); } catch { return null; } }
  protected setView(mode: string): void {
    this.viewMode.set(mode);
    try { localStorage.setItem('cruce-view', mode); } catch { /* View still works without storage. */ }
  }
  protected changePageSize(value: string): void {
    this.publicationPageSize.set(Number(value)); this.page.set(1);
    if (this.screen() === 'moderation') this.loadModeration(); else this.loadPosts();
  }
  protected tagNames(text: string): string[] { return text.split(/\s+/).filter(Boolean); }
  protected selectTag(name: string): void {
    const selected = this.tagNames(this.postForm.tags);
    const index = selected.findIndex(t => t.toLocaleLowerCase() === ('#' + name).toLocaleLowerCase());
    if (index >= 0) selected.splice(index, 1);
    else if (selected.length < 8) selected.push('#' + name);
    this.postForm.tags = selected.join(' ');
  }
  protected tagSelected(name: string): boolean {
    return this.tagNames(this.postForm.tags).some(t => t.toLocaleLowerCase() === ('#' + name).toLocaleLowerCase());
  }
  protected filterTag(name: string): void {
    this.filters.tag = name.replace(/^#/, '').toLocaleLowerCase(); this.page.set(1); this.loadPosts();
  }
  protected loadTags(admin = false): void {
    this.run(this.http.get<Tag[]>(admin ? '/api/admin/tags' : '/api/tags'), tags => this.tags.set(tags));
  }
  protected editTag(tag: Tag): void { this.tagForm = { id: tag.id, name: tag.name, active: tag.active }; }
  protected saveTag(): void {
    const { id, ...body } = this.tagForm;
    const request = id ? this.http.put('/api/admin/tags/' + id, body, { headers: this.headers() })
      : this.http.post('/api/admin/tags', body, { headers: this.headers() });
    this.run(request, () => { this.tagForm = { id: '', name: '', active: true }; this.loadTags(true); });
  }
  protected viewPost(id: string): void {
    this.run(this.http.get<Detail>('/api/publications/' + id), detail => {
      this.detail.set(detail); this.screen.set('detail'); this.reviewNote = ''; this.confirmClose.set(false); this.showReport.set(false);
    });
  }
  protected editPost(): void {
    const post = this.detail()!.publication;
    this.postForm = { ...post, deadline: this.localDate(post.deadline), eventAt: post.eventAt ? this.localDate(post.eventAt) : '' };
    this.screen.set('publish'); this.preview.set(false);
  }
  private payload(): object {
    return { ...this.postForm, deadline: new Date(this.postForm.deadline).toISOString(),
      eventAt: this.postForm.eventAt ? new Date(this.postForm.eventAt).toISOString() : null };
  }
  protected saveDraft(): void {
    const id = this.postForm.id;
    const request = id ? this.http.put<Post>('/api/publications/' + id, this.payload(), { headers: this.headers() })
      : this.http.post<Post>('/api/publications', this.payload(), { headers: this.headers() });
    this.run(request, post => { this.viewPost(post.id); });
  }
  protected submitPost(): void {
    const post = this.detail()!.publication;
    this.run(this.http.post('/api/publications/' + post.id + '/submit', { version: post.version }, { headers: this.headers() }),
      () => this.viewPost(post.id));
  }
  protected closePost(status: string): void {
    const post = this.detail()!.publication;
    this.run(this.http.post('/api/publications/' + post.id + '/close', { version: post.version, status }, { headers: this.headers() }),
      () => this.viewPost(post.id));
  }
  protected startProposal(): void {
    this.proposalForm = { offer: '', justification: '', availability: '', contact: '', supportUrl: '' };
    this.screen.set('proposal');
  }
  protected sendProposal(): void {
    this.run(this.http.post('/api/publications/' + this.detail()!.publication.id + '/proposals', this.proposalForm,
      { headers: this.headers() }), () => this.navigate('proposals'));
  }
  protected loadProposals(): void {
    this.files.set([]);
    this.run(this.http.get<Page<ProposalRow>>('/api/proposals', { params: { page: this.page() } }), r => {
      this.proposals.set(r.items); this.total.set(r.total);
    });
  }
  protected viewProfile(id: string): void {
    this.run(this.http.get<Partial<Profile>>('/api/profiles/' + id), p => { this.publicProfile.set(p); this.screen.set('public-profile'); });
  }
  protected report(): void {
    this.run(this.http.post('/api/publications/' + this.detail()!.publication.id + '/reports',
      { reason: this.reportReason }, { headers: this.headers() }), () => { this.showReport.set(false); this.reportReason = ''; this.notice.set('Reporte recibido.'); });
  }
  protected reviewPost(status: string): void {
    const post = this.detail()!.publication;
    this.run(this.http.post('/api/admin/publications/' + post.id + '/review',
      { status, note: this.reviewNote, version: post.version }, { headers: this.headers() }),
      () => this.viewPost(post.id));
  }
  protected loadMembers(): void { this.loadAdmin<MemberRow>('members', r => this.members.set(r.items)); }
  protected loadModeration(): void { this.loadAdmin<PostRow>('publications', r => this.posts.set(r.items)); }
  protected loadReports(): void { this.loadAdmin<ReportRow>('reports', r => this.reports.set(r.items)); }
  protected loadAudit(): void { this.loadAdmin<AuditRow>('audit', r => this.audits.set(r.items)); }
  private loadAdmin<T>(resource: string, done: (r: Page<T>) => void): void {
    this.run(this.http.get<Page<T>>('/api/admin/' + resource, { params: { page: this.page(), pageSize: this.publicationPageSize() } }), r => { done(r); this.total.set(r.total); });
  }
  protected reviewMember(member: MemberRow): void {
    this.selectedMember.set(member); this.reviewNote = member.verificationNote; this.reviewStatus = member.verification;
    this.memberRoles = [...member.roles]; this.memberSuspended = member.suspended;
    if (this.can('users.manage')) this.loadRoles();
  }
  protected verifyMember(): void {
    this.run(this.http.post('/api/admin/members/' + this.selectedMember()!.id + '/verify',
      { status: this.reviewStatus, note: this.reviewNote }, { headers: this.headers() }), () => {
        this.selectedMember.set(null); this.loadMembers();
      });
  }
  protected saveMemberAccess(): void {
    this.run(this.http.put('/api/admin/members/' + this.selectedMember()!.id + '/access',
      { suspended: this.memberSuspended, roles: this.memberRoles }, { headers: this.headers() }), () => {
        this.selectedMember.set(null); this.loadMembers();
      });
  }
  protected updateReport(status: string): void {
    this.run(this.http.post('/api/admin/reports/' + this.selectedReport!.id + '/review',
      { status, note: this.reviewNote }, { headers: this.headers() }), () => { this.selectedReport = null; this.loadReports(); });
  }
  protected loadCategories(admin = false): void {
    this.run(this.http.get<Category[]>(admin ? '/api/admin/categories' : '/api/categories'), c => this.categories.set(c));
  }
  protected editCategory(c: Category): void { this.categoryForm = { ...c, parentId: c.parentId || '' }; }
  protected saveCategory(): void {
    const { id, ...fields } = this.categoryForm;
    const body = { ...fields, parentId: fields.parentId || null };
    const req = id ? this.http.put('/api/admin/categories/' + id, body, { headers: this.headers() })
      : this.http.post('/api/admin/categories', body, { headers: this.headers() });
    this.run(req, () => { this.categoryForm = { id: '', name: '', parentId: '', active: true }; this.loadCategories(true); });
  }
  protected loadRoles(): void { this.run(this.http.get<RoleCatalog>('/api/admin/roles'), r => this.roles.set(r)); }
  protected saveRole(): void {
    this.run(this.http.put('/api/admin/roles/' + this.roleForm.code, this.roleForm, { headers: this.headers() }),
      () => { this.roleForm = { code: '', name: '', permissions: [] }; this.loadRoles(); });
  }
  protected editRole(role: Role): void { this.roleForm = { ...role, permissions: [...role.permissions] }; }
  protected toggle(items: string[], value: string, event: Event): void {
    if ((event.target as HTMLInputElement).checked) items.push(value);
    else { const i = items.indexOf(value); if (i >= 0) items.splice(i, 1); }
  }
  protected paginate(delta: number): void {
    this.page.update(p => p + delta);
    switch (this.screen()) {
      case 'discover': case 'own': this.loadPosts(); break;
      case 'proposals': this.loadProposals(); break;
      case 'members': this.loadMembers(); break;
      case 'moderation': this.loadModeration(); break;
      case 'reports': this.loadReports(); break;
      case 'audit': this.loadAudit(); break;
    }
  }
  protected pageSize(): number {
    if (['discover', 'own', 'moderation'].includes(this.screen())) return this.publicationPageSize();
    return ['members', 'reports', 'audit'].includes(this.screen()) ? 20 : 12;
  }
  protected totalPages(): number { return Math.max(1, Math.ceil(this.total() / this.pageSize())); }
  protected upload(event: Event, publicationId: string | null, proposalId: string | null): void {
    const file = (event.target as HTMLInputElement).files?.[0];
    if (!file) return;
    this.run(this.http.post<{ id: string; url: string }>('/api/files/upload',
      { publicationId, proposalId, name: file.name, mimeType: file.type, size: file.size }, { headers: this.headers() }), result => {
        this.run(this.http.put(result.url, file, { headers: { 'Content-Type': file.type } }), () => {
          this.notice.set('Archivo cargado.');
          if (publicationId) this.viewPost(publicationId);
          else this.loadFiles(proposalId!);
        });
      });
  }
  protected loadFiles(proposalId: string): void {
    this.run(this.http.get<FileItem[]>('/api/files', { params: { proposalId } }), f => this.files.set(f));
  }
  protected download(id: string): void {
    this.run(this.http.get<{ url: string }>('/api/files/' + id), f => { window.location.assign(f.url); });
  }
  private emptyProfile() {
    return { name: '', role: '', organization: '', jobTitle: '', specialties: '', location: '', professionalUrl: '', contact: '', evidenceUrl: '' };
  }
  private emptyPost() {
    return { id: '', kind: this.isJournalist() ? 'request' : 'opportunity', title: '', type: '', summary: '',
      description: '', offer: '', speaker: '', section: '', location: '', modality: '', eventAt: '', deadline: '',
      categoryId: '', tags: '', contact: '', supportUrl: '', version: 0 };
  }
  private localDate(value: string): string {
    const date = new Date(value);
    return new Date(date.getTime() - date.getTimezoneOffset() * 60000).toISOString().slice(0, 16);
  }
}
