import { useState } from 'react'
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

function App() {
  const [page, setPage] = useState('Calls')
  const [number, setNumber] = useState('')
  const [keypad, setKeypad] = useState(true)
  const [dnd, setDnd] = useState(false)
  const [dark, setDark] = useState(false)
  const [account, setAccount] = useState(false)

  return (
    <div className={`app ${dark ? 'dark' : ''}`}>
      <header>
        <div className="brand">
          <img src="/assets/company-logo.png" />
          <span>JPGStudios Voice</span>
        </div>

        <div className="search">
          <Search size={20}/>
          <input placeholder="Search calls, messages and contacts"/>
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
            Hi, sign in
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
          <p className="muted">
            {page === 'Calls'
              ? 'Sign in to view call history.'
              : page === 'About'
              ? 'Application information'
              : 'Company sign-in required.'}
          </p>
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
                <h3>● Sign in required</h3>
                <p>Company phone connection</p>
              </div>

              <button className="primary"
                onClick={() => setAccount(true)}>
                Sign in to your company account
              </button>
            </div>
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
            <p>No account connected</p>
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
            <small>Not synchronized yet</small>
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
            <p className="muted">
              Company authentication is not connected
              in this development build.
            </p>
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
