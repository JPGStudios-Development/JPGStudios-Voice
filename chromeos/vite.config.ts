import { defineConfig, type Plugin } from 'vite'
import react from '@vitejs/plugin-react'
import { randomBytes } from 'node:crypto'

const portal = 'https://portal.jpgstudiosproductionsllc.com'
const messaging = 'https://sms.jpgstudiosproductionsllc.com'
function voiceBridge(): Plugin {
  const sessions = new Map<string, { cookie: string; expires: number }>()
  return { name: 'voice-local-bridge', configureServer(server) {
    server.middlewares.use('/voice-api', async (req, res) => {
      res.setHeader('Cache-Control', 'no-store')
      res.setHeader('Content-Type', 'application/json')
      const reply = (status: number, data: unknown) => { res.statusCode = status; res.end(JSON.stringify(data)) }
      const path = req.url || ''
      const method = req.method || 'GET'
      // Development bridge is loopback-only; never expose credentials over LAN HTTP.
      const host = req.headers.host || ''
      if (!/^(localhost|127\.0\.0\.1)(:\d+)?$/.test(host)) return reply(403, {error:'Use localhost'})
      if (method !== 'GET' && req.headers.origin !== 'http://' + host) return reply(403, {error:'Origin rejected'})
      const id = (req.headers.cookie || '').match(/(?:^|;\s*)voice_session=([a-f0-9]{64})(?:;|$)/)?.[1] || ''
      const session = sessions.get(id)
      const readBody = async () => { let body = ''; for await (const chunk of req) { body += chunk; if (body.length > 65536) throw new Error('Request too large') } return body }
      try {
        for (const [key, value] of sessions) if (value.expires < Date.now()) sessions.delete(key)
        if (path === '/login' && method === 'POST') {
          const {email,password} = JSON.parse(await readBody())
          if (typeof email !== 'string' || typeof password !== 'string') return reply(400,{error:'Invalid credentials'})
          const login = await fetch(portal+'/login',{method:'POST',redirect:'manual',body:new URLSearchParams({email,password}),signal:AbortSignal.timeout(30000)})
          const cookie = login.headers.getSetCookie().map(c=>c.split(';')[0]).join('; ')
          if (!cookie || ![200,302,303].includes(login.status)) return reply(401,{error:'Portal sign-in rejected'})
          const me = await fetch(portal+'/api/me',{headers:{Cookie:cookie},redirect:'manual',signal:AbortSignal.timeout(15000)})
          if (!me.ok) return reply(401,{error:'Portal session not verified'})
          const profile = await me.json()
          if (String(profile.status).toLowerCase() !== 'active') return reply(403,{error:'Employee account not active'})
          sessions.delete(id)
          const token = randomBytes(32).toString('hex')
          sessions.set(token,{cookie,expires:Date.now()+8*3600000})
          res.setHeader('Set-Cookie','voice_session='+token+'; HttpOnly; SameSite=Strict; Path=/voice-api; Max-Age=28800')
          return reply(200,profile)
        }
        if (!session || session.expires < Date.now()) return reply(401,{error:'Sign in required'})
        if (path === '/logout' && method === 'POST') {
          sessions.delete(id)
          res.setHeader('Set-Cookie','voice_session=; HttpOnly; SameSite=Strict; Path=/voice-api; Max-Age=0')
          const upstream = await fetch(portal+'/logout',{method:'POST',headers:{Cookie:session.cookie},redirect:'manual',signal:AbortSignal.timeout(15000)})
          return reply(200,{ok:true,serverLogoutConfirmed:[200,204,302,303].includes(upstream.status)})
        }
        const me = await fetch(portal+'/api/me',{headers:{Cookie:session.cookie},redirect:'manual',signal:AbortSignal.timeout(15000)})
        if (!me.ok) { sessions.delete(id); return reply(401,{error:'Session expired'}) }
        const profile = await me.json()
        if (String(profile.status).toLowerCase() !== 'active') { sessions.delete(id); return reply(403,{error:'Account inactive'}) }
        if (path === '/me' && method === 'GET') return reply(200,profile)
        const allowed = method === 'GET' && /^\/api\/(messages|internal\/(messages|directory|groups(?:\/\d+\/messages)?))$/.test(path) || method === 'POST' && /^\/api\/(messages\/send|internal\/(messages\/send|groups\/\d+\/messages\/send))$/.test(path)
        if (!allowed) return reply(404,{error:'Unsupported endpoint'})
        const upstream = await fetch(messaging+path,{method,headers:{'X-Portal-Session':session.cookie,'Content-Type':'application/json'},body:method==='POST'?await readBody():undefined,redirect:'manual',signal:AbortSignal.timeout(15000)})
        if (!upstream.ok) return reply(upstream.status >=400 ? upstream.status : 502,{error:'Messaging request failed'})
        return reply(200,await upstream.json())
      } catch { return reply(502,{error:'Company service unavailable or response invalid'}) }
    })
  }}
}
export default defineConfig({ plugins:[react(),voiceBridge()] })
