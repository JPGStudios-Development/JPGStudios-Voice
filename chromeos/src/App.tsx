import { useState, useEffect } from 'react'
import {
  Phone, MessageSquare, Contact, Settings,
  Info, Search, UserCircle, Delete, ChevronDown,
  ChevronUp, Users
} from 'lucide-react'
import './App.css'

const pages = [
  { name: 'Calls', icon: Phone },
  { name: 'Messages', icon: MessageSquare },
  { name: 'Contacts', icon: Contact },
  { name: 'Settings', icon: Settings },
  { name: 'About', icon: Info }
]

const digits = [
  ['1',''], ['2','ABC'], ['3','DEF'],
  ['4','GHI'], ['5','JKL'], ['6','MNO'],
  ['7','PQRS'], ['8','TUV'], ['9','WXYZ'],
  ['*',''], ['0','+'], ['#','']
]

type Profile = {name?:string; email?:string; extension?:string}
type Entry = {id?:number; body?:string; text?:string; direction?:string; sender_name?:string; from?:string; to?:string; sender?:string; recipient?:string; status?:string; created_at?:string}
type Employee = {extension?:string; display_name?:string}
async function api(path:string, payload?:unknown) {
  const response = await fetch('/voice-api'+path, {credentials:'same-origin', ...(payload===undefined?{}:{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify(payload)})})
  const data = await response.json()
  if (!response.ok) throw new Error(data.error || 'Request failed')
  return data
}
const peer = (m:Entry) => m.direction === 'outbound' ? (m.recipient || m.to || '') : (m.sender || m.from || '')
function App() {
  const [page, setPage] = useState('Calls')
  const [number, setNumber] = useState('')
  const [keypad, setKeypad] = useState(true)
  const [dnd, setDnd] = useState(false)
  const [dark, setDark] = useState(false)
  const [account, setAccount] = useState(false)

  const [profile,setProfile] = useState<Profile|null>(null)
  const [email,setEmail] = useState('')
  const [password,setPassword] = useState('')
  const [busy,setBusy] = useState(false)
  const [error,setError] = useState('')
  const [entries,setEntries] = useState<Entry[]>([])
  const [directory,setDirectory] = useState<Employee[]>([])
  const [groups,setGroups] = useState<{id:number;name:string}[]>([])
  const [recipient,setRecipient] = useState('')
  const [draft,setDraft] = useState('')
  const [messageError,setMessageError] = useState('')
  useEffect(()=>{api('/me').then(setProfile).catch(()=>{})},[])
  useEffect(()=>{
    if (!profile) return
    let active=true
    const refresh=async()=>{
      try {
        const [external,internal,people,groupData]=await Promise.all([api('/api/messages'),api('/api/internal/messages'),api('/api/internal/directory'),api('/api/internal/groups')])
        const history=recipient.startsWith('group:') ? await api('/api/internal/groups/'+recipient.slice(6)+'/messages') : null
        if(active){setEntries(history ? history.messages || [] : [...(external.messages || []),...(internal.messages || [])]);setDirectory(people.employees || []);setGroups(groupData.groups || []);setMessageError('')}
      } catch(e){if(active)setMessageError(String(e))}
    }
    void refresh()
    const timer=setInterval(refresh,5000)
    return ()=>{active=false;clearInterval(timer)}
  },[profile,recipient])
  async function login(){
    setBusy(true);setError('')
    try{setProfile(await api('/login',{email,password}));setAccount(false)}
    catch(e){setError(String(e))}
    finally{setPassword('');setBusy(false)}
  }
  async function logout(){
    setBusy(true);setError('')
    try{const result=await api('/logout',{});if(!result.serverLogoutConfirmed)setError('Local session cleared; portal logout not confirmed')}
    catch(e){setError(String(e))}
    finally{setProfile(null);setEntries([]);setDirectory([]);setGroups([]);setRecipient('');setDraft('');setBusy(false)}
  }
  async function send(){
    if(!recipient.trim()||!draft.trim())return
    setBusy(true);setMessageError('')
    try{const to=recipient.trim();await api(to.startsWith('group:')?'/api/internal/groups/'+to.slice(6)+'/messages/send':/^\d{4}$/.test(to)?'/api/internal/messages/send':'/api/messages/send',{to,text:draft.trim()});setDraft('')}
    catch(e){setMessageError(String(e))}
    finally{setBusy(false)}
  }
  const [search,setSearch] = useState('')
  const [newMessage,setNewMessage] = useState(false)
  const conversations = [...new Set(entries.map(peer).filter(Boolean))].filter(p=>!search||p.toLowerCase().includes(search.toLowerCase())||directory.some(d=>d.extension===p&&d.display_name?.toLowerCase().includes(search.toLowerCase())))
  const nameFor = (p:string) => directory.find(d=>d.extension===p)?.display_name || groups.find(g=>'group:'+g.id===p)?.name || p
  return (
    <div className={`app ${dark ? 'dark' : ''}`}>
      <header>
        <div className="brand">
          <img src="/assets/company-logo.png" />
          <span>JPGStudios Voice</span>
        </div>

        <div className="search">
          <Search size={20}/>
          <input value={search} onChange={e=>setSearch(e.target.value)} placeholder="Search calls, messages and contacts"/>
        </div>

        <div className="header-actions">
          <label className="dnd">
            Do not disturb
            <input type="checkbox" checked={dnd}
              onChange={e => setDnd(e.target.checked)}/>
          </label>

          <span className="status">● Offline</span>

          <button className="account"
            onClick={() => setAccount(true)}>
            <UserCircle size={32}/>
            {profile ? 'Hi, '+(profile.name || profile.email || 'Employee') : 'Hi, sign in'}
            <ChevronDown size={16}/>
          </button>
        </div>
      </header>

      <main>
        <nav>
          {pages.map(({name, icon: Icon}) => (
            <button key={name} title={name}
              aria-label={name}
              className={page === name ? 'selected' : ''}
              onClick={() => setPage(name)}>
              <Icon size={23}/>
            </button>
          ))}
        </nav>

        <aside className="panel activity">
          <h3>{page}</h3>
          {page==='Messages' && profile ? <><button className="new-message" onClick={()=>{setRecipient('');setNewMessage(true)}}>+　Send new message</button>{[...new Set([...conversations,...groups.map(g=>'group:'+g.id)])].map(p=><button key={p} className={'conversation '+(recipient===p?'active':'')} onClick={()=>{setRecipient(p);setNewMessage(false)}}><strong>{nameFor(p)}</strong><small>{p.startsWith('group:')?'Group conversation':p}</small></button>)}</> : <p className="muted">
            {page === 'Calls'
              ? 'Sign in to view call history.'
              : page === 'About'
              ? 'Application information'
              : profile ? 'Company account connected.' : 'Company sign-in required.'}
          </p>}
        </aside>

        <section className="panel workspace">
          {page === 'Calls' ? (
            <div className="welcome">
              <div className="welcome-icon">
                <Phone size={34}/>
              </div>

              <h1>Welcome to JPGStudios Voice</h1>
              <p className="muted">
                Sign in to access your company communications.
              </p>

              <div className="service">
                <small>PHONE SERVICE</small>
                <h3>{profile ? '● Phone offline' : '● Sign in required'}</h3>
                <p>Company phone connection</p>
              </div>

              <button className="primary"
                onClick={() => setAccount(true)}>
                Sign in to your company account
              </button>
            </div>
          ) : page === 'Messages' && profile ? (
            <div className="message-workspace">
              <div className="message-heading">{recipient ? nameFor(recipient) : 'Messages'}</div>
              {newMessage && <input className="recipient" value={recipient} onChange={e=>setRecipient(e.target.value)} placeholder="Enter an extension or phone number"/>}
              <div className="message-thread">{!recipient ? <p className="muted empty-thread">Select a conversation or start a new message.</p> : entries.filter(m=>recipient.startsWith('group:')||peer(m)===recipient).sort((a,b)=>(a.created_at||'').localeCompare(b.created_at||'')).map((m,i)=><div className={'message-row '+(m.direction==='outbound'?'outbound':'')} key={i}><div className="bubble"><small>{m.sender_name||m.sender||m.direction}</small><p>{m.body||m.text}</p><small>{m.created_at ? new Date(m.created_at).toLocaleString() : ''} {m.status}</small></div></div>)}</div>
              <p role="status" className="message-error">{messageError}</p>
              <form className="composer" onSubmit={e=>{e.preventDefault();void send()}}><textarea value={draft} onChange={e=>setDraft(e.target.value)} placeholder="Write a message…"/><button className="primary" aria-label="Send message" disabled={busy||!recipient||!draft.trim()}>➤</button></form>
            </div>
          ) : page === 'Contacts' && profile ? (
            <div className="welcome"><h1>Company directory</h1>{directory.map(p=><div key={p.extension}><button onClick={()=>{setRecipient(p.extension||'');setNewMessage(false);setPage('Messages')}}>{p.display_name} · {p.extension}</button></div>)}<p>{messageError}</p></div>
          ) : page === 'About' ? (
            <div className="welcome">
              <img className="about-logo"
                src="/assets/voice-logo.png"/>
              <h1>JPGStudios Voice</h1>
              <p>ChromeOS Development · Alpha</p>
              <p>JPGStudios Productions LLC</p>
              <p className="muted">
                Your company communications workspace.
              </p>
            </div>
          ) : page === 'Settings' ? (
            <div className="welcome">
              <Settings size={40}/>
              <h1>Settings</h1>
              <div className="service">
                <h3>Appearance</h3>
                <button onClick={() => setDark(!dark)}>
                  {dark ? 'Switch to light mode' : 'Switch to dark mode'}
                </button>
              </div>
              <p className="muted">
                Company settings require authentication.
              </p>
            </div>
          ) : (
            <div className="welcome">
              {page === 'Messages'
                ? <MessageSquare size={40}/>
                : <Users size={40}/>}
              <h1>{page}</h1>
              <p>Sign in to access your company {page.toLowerCase()}.</p>
              <button className="primary"
                onClick={() => setAccount(true)}>
                Sign in
              </button>
            </div>
          )}
        </section>

        <aside className="panel phone">
          <h2>Phone</h2>

          <div className="caller">
            <small>CALL AS</small>
            <p>{profile ? profile.name || profile.email : 'No account connected'}</p>
          </div>

          <div className="dial-input">
            <input value={number}
              placeholder="Enter a name or number"
              onChange={e => setNumber(e.target.value)}/>
            <button disabled title="Phone service offline">
              <Phone size={20}/>
            </button>
          </div>

          <div className="company-contacts">
            <Users size={25}/>
            <strong>Company contacts</strong>
            <small>{profile ? directory.length+' employees' : 'Not synchronized yet'}</small>
          </div>

          {keypad && (
            <>
              <div className="keypad">
                {digits.map(([digit, letters]) => (
                  <button key={digit}
                    onClick={() => setNumber(n => n + digit)}>
                    <span>{digit}</span>
                    <small>{letters || '\u00a0'}</small>
                  </button>
                ))}
              </div>
              <button className="backspace"
                onClick={() => setNumber(n => n.slice(0,-1))}>
                <Delete size={22}/>
              </button>
            </>
          )}

          <button className="keypad-toggle"
            onClick={() => setKeypad(!keypad)}>
            {keypad ? <ChevronDown size={17}/> : <ChevronUp size={17}/>}
            {keypad ? 'Hide keypad' : 'Show keypad'}
          </button>
        </aside>
      </main>

      <footer>
        <span>© 2026 JPGStudios Productions LLC</span>
        <span>ChromeOS · Alpha Development</span>
      </footer>

      {account && (
        <div className="overlay">
          <div className="dialog">
            <img src="/assets/company-logo.png"/>
            <h2>Company sign-in</h2>
            <p>JPGStudios Productions LLC</p>
            {profile ? <><p>{profile.name} · {profile.email}</p><button disabled={busy} onClick={logout}>Sign out</button></> : <form onSubmit={e=>{e.preventDefault();void login()}}>
              <input style={{border:'1px solid #999',padding:12,marginBottom:12}} type="email" autoComplete="username" required value={email} onChange={e=>setEmail(e.target.value)} placeholder="Company email"/>
              <input style={{border:'1px solid #999',padding:12,marginBottom:12}} type="password" autoComplete="current-password" required value={password} onChange={e=>setPassword(e.target.value)} placeholder="Password"/>
              <button className="primary" disabled={busy}>{busy?'Verifying company account…':'Sign in'}</button>
            </form>}
            <p role="status">{error}</p>
            <button className="primary"
              onClick={() => setAccount(false)}>
              Close
            </button>
          </div>
        </div>
      )}
    </div>
  )
}

export default App
