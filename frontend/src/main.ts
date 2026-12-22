import { Component, signal, computed } from '@angular/core';
import { bootstrapApplication } from '@angular/platform-browser';
import { FormsModule } from '@angular/forms';
import { CurrencyPipe } from '@angular/common';

type Status = 'draft'|'submitted'|'approved'|'rejected';
interface Purchase {id:string; title:string; amount:number; status:Status; version:number}
interface AuditEvent {fromStatus:Status;toStatus:Status;version:number;occurredAt:string}

async function request<T>(path:string,method='GET',payload?:object):Promise<T>{
  const response=await fetch(path,{method,...(payload?{headers:{'Content-Type':'application/json'},body:JSON.stringify(payload)}:{})});
  if(!response.ok)throw Error('Request failed ('+response.status+'). Reload to check the latest state.');
  return await response.json() as T;
}

@Component({
 selector:'app-root', standalone:true, imports:[FormsModule,CurrencyPipe],
 template:`
 <header><strong>ENTERPRISE / CORE</strong><span>Procurement workspace · Local prototype</span></header>
 <main><div class="intro"><div><p class="kicker">PROCUREMENT</p><h1>Purchase requests</h1><p>Submit, review and track decisions in one workspace.</p></div><button (click)="load()" [disabled]="busy()">Refresh</button></div>
 <section class="metrics" aria-label="Procurement metrics"><div><small>Requests</small><strong>{{items().length}}</strong></div><div><small>Awaiting decision</small><strong>{{pending()}}</strong></div><div><small>Approved value</small><strong>{{approved() | currency:'USD'}}</strong></div></section>
 <p role="status">{{message()}}</p>
 <div class="layout"><section class="panel"><h2>Requests</h2>
 @if (items().length===0) {<p>No requests yet.</p>}
 @for (item of items(); track item.id) {
 <article><div><h3>{{item.title}}</h3><p>{{item.amount | currency:'USD'}} · {{item.status}} · v{{item.version}}</p></div><div class="actions">
 @if(item.status==='draft'){<button (click)="move(item,'submitted')" [disabled]="busy()">Submit</button>}
 @if(item.status==='submitted'){<button (click)="move(item,'approved')" [disabled]="busy()">Approve</button><button class="secondary" (click)="move(item,'rejected')" [disabled]="busy()">Reject</button>}
 <button class="secondary" (click)="history(item)" [disabled]="busy()">History</button></div></article>
 }
 @if(selected()){<h3>Transition history · {{selected()}}</h3>@for(event of events();track event.version){<p>{{event.fromStatus}} → {{event.toStatus}} · v{{event.version}} · {{event.occurredAt}}</p>}@empty{<p>No transitions recorded.</p>}}
 </section><section class="panel"><h2>New purchase request</h2><form (ngSubmit)="create()"><label>Title<input name="title" [(ngModel)]="title" required maxlength="150"></label><label>Amount (USD)<input name="amount" type="number" [(ngModel)]="amount" required min="0.01" max="1000000" step="0.01"></label><button type="submit" [disabled]="busy()">Create draft</button></form><p class="warning">Local demo: all actions are available to one operator. No authentication or real approvals.</p></section></div>
 </main>`
})
class App {
  items=signal<Purchase[]>([]); message=signal('Loading…');busy=signal(false);
  title='';amount=0;selected=signal('');events=signal<AuditEvent[]>([]);
  pending=computed(()=>this.items().filter(x=>x.status==='submitted').length);
  approved=computed(()=>this.items().filter(x=>x.status==='approved').reduce((v,x)=>v+x.amount,0));
  constructor(){void this.load();}
  private async refresh(){this.items.set(await request<Purchase[]>('/api/purchases'));}
  async load(){this.busy.set(true);try{await this.refresh();this.message.set('Library up to date.');}catch(e){this.message.set(String(e));}finally{this.busy.set(false);}}
  async create(){if(!this.title.trim()||!Number.isFinite(this.amount)||this.amount<=0){this.message.set('Enter a title and positive amount.');return;}
    this.busy.set(true);try{await request<Purchase>('/api/purchases','POST',{title:this.title,amount:this.amount});this.title='';this.amount=0;await this.refresh();this.message.set('Draft created.');}catch(e){this.message.set(String(e));}finally{this.busy.set(false);}}
  async move(item:Purchase,target:Status){this.busy.set(true);try{await request('/api/purchases/'+item.id+'/status','PATCH',{target,version:item.version});await this.refresh();this.selected.set('');this.message.set('Status updated.');}catch(e){this.message.set(String(e));}finally{this.busy.set(false);}}
  async history(item:Purchase){this.busy.set(true);try{this.events.set(await request<AuditEvent[]>('/api/purchases/'+item.id+'/history'));this.selected.set(item.title);}catch(e){this.message.set(String(e));}finally{this.busy.set(false);}}
}
bootstrapApplication(App).catch(console.error);
