import { initializeApp } from 'firebase-admin/app'
import { getDatabase } from 'firebase-admin/database'
import { onRequest } from 'firebase-functions/v2/https'
import nodemailer from 'nodemailer'

const defaultDbUrl = process.env.FIREBASE_DATABASE_URL
initializeApp(defaultDbUrl ? { databaseURL: defaultDbUrl } : undefined)

const rtdb = getDatabase()

const DEFAULT_PUBLIC_ORIGIN = (process.env.PUBLIC_ORIGIN || '').replace(/\/+$/, '')
const CONFIG_NODE = 'ConfigCorreoSecretos'

const rateBuckets = new Map()

function isRateLimited(key, maxRequests = 10, windowMs = 60_000) {
  const now = Date.now()
  const entry = rateBuckets.get(key)
  if (!entry || now > entry.resetAt) {
    rateBuckets.set(key, { count: 1, resetAt: now + windowMs })
    return false
  }
  entry.count += 1
  return entry.count > maxRequests
}

function getClientIp(req) {
  const fwd = String(req.headers['x-forwarded-for'] || '').split(',')[0].trim()
  return fwd || req.ip || 'unknown'
}

function sanitizeSecret(val) {
  return String(val || '').trim()
}

function readEnvFallback(envKey) {
  return sanitizeSecret(process.env[envKey])
}

function maskEmail(email) {
  const clean = String(email || '').trim()
  const at = clean.indexOf('@')
  if (at <= 0 || at >= clean.length - 1) return '***'
  const local = clean.slice(0, at)
  const domain = clean.slice(at + 1)
  const visible = local.length <= 2 ? local.slice(0, 1) : local.slice(0, 2)
  return `${visible}***@${domain}`
}

function maskSecret(val) {
  const clean = sanitizeSecret(val)
  if (!clean) return ''
  if (clean.length <= 4) return '••••'
  return `${clean.slice(0, 2)}••••••${clean.slice(-2)}`
}

function escapeHtml(str) {
  return String(str || '')
    .replaceAll('&', '&amp;')
    .replaceAll('<', '&lt;')
    .replaceAll('>', '&gt;')
    .replaceAll('"', '&quot;')
    .replaceAll("'", '&#39;')
}

function normalizeOrigin(raw) {
  const trimmed = String(raw || '').trim().replace(/\/+$/, '')
  if (!trimmed) return DEFAULT_PUBLIC_ORIGIN
  try {
    const parsed = new URL(trimmed)
    if (parsed.protocol === 'https:' || parsed.hostname === 'localhost') {
      return `${parsed.protocol}//${parsed.host}`
    }
  } catch {
    // fallback default
  }
  return DEFAULT_PUBLIC_ORIGIN
}

async function getEffectiveMailConfig() {
  const snap = await rtdb.ref(CONFIG_NODE).get()
  const doc = snap.exists() ? snap.val() || {} : {}

  const webUser = sanitizeSecret(doc.gmailUser)
  const webPass = sanitizeSecret(doc.gmailAppPassword)
  const envUser = readEnvFallback('GMAIL_USER')
  const envPass = readEnvFallback('GMAIL_APP_PASSWORD')

  const user = webUser || envUser
  const pass = webPass || envPass
  const habilitado = doc.habilitado !== false
  const fuente = webUser || webPass ? 'web' : envUser && envPass ? 'secret_manager' : 'ninguno'

  return {
    user,
    pass,
    remitenteNombre: String(doc.remitenteNombre || 'Credencial Virtual').trim() || 'Credencial Virtual',
    smtpHost: String(doc.smtpHost || 'smtp.gmail.com').trim() || 'smtp.gmail.com',
    smtpPort: Number(doc.smtpPort || 465) || 465,
    habilitado,
    configurado: Boolean(user && pass && habilitado),
    fuente,
    updatedAt: String(doc.updatedAt || ''),
    updatedBy: String(doc.updatedBy || '')
  }
}

async function createTransporter(cfg) {
  return nodemailer.createTransport({
    host: cfg.smtpHost || 'smtp.gmail.com',
    port: Number(cfg.smtpPort || 465),
    secure: Number(cfg.smtpPort || 465) === 465,
    auth: {
      user: cfg.user,
      pass: cfg.pass
    }
  })
}

async function requireAdmin(req, res) {
  const email = String(req.headers['x-admin-email'] || '').trim().toLowerCase()
  const password = String(req.headers['x-admin-password'] || '')

  if (!email || !password) {
    res.status(401).json({ ok: false, error: 'Se requiere sesión de administrador (rol 8 o 9).' })
    return null
  }

  const snap = await rtdb.ref('Usuarios').get()
  if (!snap.exists()) {
    res.status(403).json({ ok: false, error: 'No hay usuarios configurados.' })
    return null
  }

  const allUsers = snap.val() || {}
  const match = Object.values(allUsers).find(
    (u) => u && String(u.Codigo || '').trim().toLowerCase() === email
  )

  if (!match || String(match.Password || '') !== password) {
    res.status(401).json({ ok: false, error: 'Credenciales de administrador inválidas.' })
    return null
  }

  const perfil = String(match.Perfil || '')
  if (perfil !== '9' && perfil !== '8') {
    res.status(403).json({ ok: false, error: 'Acceso restringido exclusivamente a roles 8 y 9.' })
    return null
  }

  return { email, perfil, nombre: String(match.Nombre || email) }
}

function isActivationTokenValid(socio, providedToken) {
  const stored = String(socio?.ActivacionToken || '').trim()
  const incoming = String(providedToken || '').trim()
  if (!stored || !incoming || stored !== incoming) return false

  const expStr = String(socio?.ActivacionTokenExpira || '').trim()
  if (!expStr) return false
  const expMs = Date.parse(expStr)
  if (Number.isNaN(expMs)) return false
  return Date.now() <= expMs
}

export const mailApi = onRequest(
  {
    region: 'us-central1',
    cors: true
  },
  async (req, res) => {
    try {
      const subPath = String(req.path || '')
        .replace(/^\/api\/mail/i, '')
        .replace(/\/+$/, '') || '/'

      // 1. Public socio endpoint: enviar link de instalación + activación de contraseña
      if (req.method === 'POST' && subPath === '/enviar-activacion') {
        const ip = getClientIp(req)
        const socioKey = String(req.body?.socioKey || '').trim()
        const token = String(req.body?.token || '').trim()
        const origin = normalizeOrigin(req.body?.appBaseUrl)

        if (isRateLimited(`act-ip:${ip}`, 15, 60_000) || isRateLimited(`act-key:${socioKey}`, 4, 60_000)) {
          res.status(429).json({ ok: false, error: 'Demasiadas solicitudes. Esperá un minuto e intentá nuevamente.' })
          return
        }

        if (!socioKey || !token) {
          res.status(400).json({ ok: false, error: 'Faltan parámetros socioKey o token.' })
          return
        }

        const socioSnap = await rtdb.ref(`Socios/${socioKey}`).get()
        if (!socioSnap.exists()) {
          res.status(404).json({ ok: false, error: 'Socio no encontrado.' })
          return
        }

        const socio = socioSnap.val() || {}
        if (!isActivationTokenValid(socio, token)) {
          res.status(403).json({ ok: false, error: 'Token de activación inválido o expirado.' })
          return
        }

        const mailDestino = String(socio.Mail || '').trim()
        if (!mailDestino || !mailDestino.includes('@')) {
          res.status(400).json({ ok: false, error: 'El socio no tiene un correo electrónico válido registrado.' })
          return
        }

        const cfg = await getEffectiveMailConfig()
        if (!cfg.configurado) {
          res.status(503).json({
            ok: false,
            error: 'El correo SMTP del club todavía no está configurado en /admin/correo.'
          })
          return
        }

        const installUrl = `${origin}/${encodeURIComponent(socioKey)}`
        const activateUrl = `${origin}/activar-cuenta/${encodeURIComponent(socioKey)}/${encodeURIComponent(token)}`
        const nombre = escapeHtml(socio.Nombre || 'Socio/a')
        const codigoText = socio.Codigo ? `<p><strong>N.° de Socio:</strong> ${escapeHtml(socio.Codigo)}</p>` : ''

        const transporter = await createTransporter(cfg)
        await transporter.sendMail({
          from: `"${cfg.remitenteNombre}" <${cfg.user}>`,
          to: mailDestino,
          subject: `${cfg.remitenteNombre} — Acceso e Instalación de Credencial Virtual`,
          html: `
            <div style="font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto; color: #222;">
              <h2 style="color: #0d6efd;">Credencial Virtual — ${escapeHtml(cfg.remitenteNombre)}</h2>
              <p>Hola <strong>${nombre}</strong>,</p>
              ${codigoText}
              <p>Recibimos tu solicitud de acceso a tu Credencial Virtual. Podés usar cualquiera de estos dos enlaces:</p>
              <p style="margin: 20px 0;">
                <a href="${activateUrl}" style="background:#0d6efd;color:#fff;padding:12px 20px;border-radius:6px;text-decoration:none;display:inline-block;font-weight:bold;">
                  Crear / Restablecer mi contraseña
                </a>
              </p>
              <p style="font-size:13px;color:#555;">(Este enlace de contraseña vence en 24 horas.)</p>
              <hr style="border:none;border-top:1px solid #e5e5e5;margin:20px 0;" />
              <p><strong>Link directo de instalación de tu Credencial:</strong></p>
              <p><a href="${installUrl}">${installUrl}</a></p>
              <p style="font-size:12px;color:#666;">Al abrir este enlace en tu celular, tu credencial quedará instalada y recordada automáticamente.</p>
            </div>
          `
        })

        res.status(200).json({
          ok: true,
          maskedEmail: maskEmail(mailDestino),
          message: `Enviamos el correo con tu link de instalación y creación de contraseña a ${maskEmail(mailDestino)}.`
        })
        return
      }

      // 2. Admin endpoint: enviar correo de bienvenida al aprobar socio con Código
      if (req.method === 'POST' && subPath === '/enviar-bienvenida') {
        const admin = await requireAdmin(req, res)
        if (!admin) return

        const socioKey = String(req.body?.socioKey || '').trim()
        const origin = normalizeOrigin(req.body?.appBaseUrl)
        if (!socioKey) {
          res.status(400).json({ ok: false, error: 'Falta socioKey.' })
          return
        }

        const socioSnap = await rtdb.ref(`Socios/${socioKey}`).get()
        if (!socioSnap.exists()) {
          res.status(404).json({ ok: false, error: 'Socio no encontrado.' })
          return
        }

        const socio = socioSnap.val() || {}
        const mailDestino = String(socio.Mail || '').trim()
        if (!mailDestino || !mailDestino.includes('@')) {
          res.status(400).json({ ok: false, error: 'El socio no tiene un correo electrónico válido.' })
          return
        }

        const cfg = await getEffectiveMailConfig()
        if (!cfg.configurado) {
          res.status(503).json({
            ok: false,
            error: 'Socio aprobado, pero el correo SMTP no está configurado en /admin/correo.'
          })
          return
        }

        const installUrl = `${origin}/${encodeURIComponent(socioKey)}`
        const nombre = escapeHtml(socio.Nombre || 'Socio/a')
        const codigo = escapeHtml(socio.Codigo || '')

        const transporter = await createTransporter(cfg)
        await transporter.sendMail({
          from: `"${cfg.remitenteNombre}" <${cfg.user}>`,
          to: mailDestino,
          subject: `${cfg.remitenteNombre} — ¡Tu Credencial Virtual fue aprobada!`,
          html: `
            <div style="font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto; color: #222;">
              <h2 style="color: #198754;">¡Tu Credencial Virtual está activa!</h2>
              <p>Hola <strong>${nombre}</strong>,</p>
              <p>La administración aprobó tu registro y te asignó el <strong>Código de Socio N.° ${codigo}</strong>.</p>
              <p style="margin: 20px 0;">
                <a href="${installUrl}" style="background:#198754;color:#fff;padding:12px 20px;border-radius:6px;text-decoration:none;display:inline-block;font-weight:bold;">
                  Abrir e Instalar mi Credencial
                </a>
              </p>
              <p>Link directo: <a href="${installUrl}">${installUrl}</a></p>
              <p style="font-size:12px;color:#666;">También podés ingresar en cualquier momento con tu DNI y contraseña.</p>
            </div>
          `
        })

        res.status(200).json({
          ok: true,
          maskedEmail: maskEmail(mailDestino),
          message: `Correo de bienvenida enviado a ${maskEmail(mailDestino)}.`
        })
        return
      }

      // 3. Admin endpoint: obtener configuración SMTP (sin exponer App Password en claro)
      if (req.method === 'GET' && subPath === '/config') {
        const admin = await requireAdmin(req, res)
        if (!admin) return

        const cfg = await getEffectiveMailConfig()
        res.status(200).json({
          ok: true,
          configurado: cfg.configurado,
          habilitado: cfg.habilitado,
          gmailUser: cfg.user,
          gmailAppPasswordMasked: maskSecret(cfg.pass),
          remitenteNombre: cfg.remitenteNombre,
          smtpHost: cfg.smtpHost,
          smtpPort: cfg.smtpPort,
          fuente: cfg.fuente,
          updatedAt: cfg.updatedAt,
          updatedBy: cfg.updatedBy
        })
        return
      }

      // 4. Admin endpoint: guardar configuración SMTP
      if (req.method === 'PUT' && subPath === '/config') {
        const admin = await requireAdmin(req, res)
        if (!admin) return

        const currentSnap = await rtdb.ref(CONFIG_NODE).get()
        const current = currentSnap.exists() ? currentSnap.val() || {} : {}

        const gmailUser = sanitizeSecret(req.body?.gmailUser) || sanitizeSecret(current.gmailUser)
        const incomingPass = sanitizeSecret(req.body?.gmailAppPassword)
        const gmailAppPassword = incomingPass || sanitizeSecret(current.gmailAppPassword)
        const remitenteNombre = String(req.body?.remitenteNombre || current.remitenteNombre || 'Credencial Virtual').trim() || 'Credencial Virtual'
        const habilitado = req.body?.habilitado !== false

        if (!gmailUser || !gmailAppPassword) {
          res.status(400).json({ ok: false, error: 'Debés completar el correo Gmail y la contraseña de aplicación (App Password).' })
          return
        }

        await rtdb.ref(CONFIG_NODE).set({
          gmailUser,
          gmailAppPassword,
          remitenteNombre,
          smtpHost: 'smtp.gmail.com',
          smtpPort: 465,
          habilitado,
          updatedAt: new Date().toISOString(),
          updatedBy: admin.email
        })

        res.status(200).json({
          ok: true,
          message: 'Configuración de correo guardada correctamente.'
        })
        return
      }

      // 5. Admin endpoint: probar envío SMTP
      if (req.method === 'POST' && subPath === '/test') {
        const admin = await requireAdmin(req, res)
        if (!admin) return

        const cfg = await getEffectiveMailConfig()
        const user = sanitizeSecret(req.body?.gmailUser) || cfg.user
        const pass = sanitizeSecret(req.body?.gmailAppPassword) || cfg.pass
        const remitenteNombre = String(req.body?.remitenteNombre || cfg.remitenteNombre || 'Credencial Virtual').trim()
        const destinatario = sanitizeSecret(req.body?.destinatario) || admin.email

        if (!user || !pass) {
          res.status(400).json({ ok: false, error: 'Falta configurar Gmail User y App Password antes de probar.' })
          return
        }

        const transporter = await createTransporter({ user, pass, smtpHost: 'smtp.gmail.com', smtpPort: 465 })
        await transporter.sendMail({
          from: `"${remitenteNombre}" <${user}>`,
          to: destinatario,
          subject: `${remitenteNombre} — Correo de prueba Credencial Virtual`,
          html: `<p>Este es un envío de prueba realizado desde <strong>/admin/correo</strong> por <strong>${escapeHtml(admin.email)}</strong>. El servicio SMTP funciona correctamente.</p>`
        })

        res.status(200).json({
          ok: true,
          message: `Correo de prueba enviado correctamente a ${destinatario}.`
        })
        return
      }

      res.status(404).json({ ok: false, error: 'Ruta de mailApi no encontrada.' })
    } catch (err) {
      console.error('mailApi error:', err)
      res.status(500).json({
        ok: false,
        error: err?.message || 'Error interno al procesar el correo.'
      })
    }
  }
)
