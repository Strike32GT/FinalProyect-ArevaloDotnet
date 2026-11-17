import type { AppUser, Museum, Reservation, Ticket, VisitSession } from '../types'

export const initialMuseums: Museum[] = [
  { id: 'mal', name: 'Museo de Arte de Lima', kind: 'Nacional', district: 'Cercado de Lima', description: 'Una mirada amplia al arte peruano desde la época precolombina hasta hoy.', image: 'https://images.unsplash.com/photo-1564399579883-451a5d44ec08?auto=format&fit=crop&w=1200&q=85', active: true },
  { id: 'larco', name: 'Museo Larco', kind: 'Privado', district: 'Pueblo Libre', description: 'Arte precolombino, jardines y una colección que dialoga con el presente.', image: 'https://images.unsplash.com/photo-1554907984-15263bfd63bd?auto=format&fit=crop&w=1200&q=85', active: true },
  { id: 'pachacamac', name: 'Museo de Sitio Pachacamac', kind: 'Nacional', district: 'Lurín', description: 'Recorre un paisaje arqueológico fundamental de la costa peruana.', image: 'https://images.unsplash.com/photo-1561214115-f2f134cc4912?auto=format&fit=crop&w=1200&q=85', active: true },
  { id: 'mncp', name: 'Museo Nacional de la Cultura Peruana', kind: 'Nacional', district: 'Cercado de Lima', description: 'Conoce las expresiones populares que forman parte de nuestra identidad.', image: 'https://images.unsplash.com/photo-1577083552431-6e5fd01aa342?auto=format&fit=crop&w=1200&q=85', active: true },
  { id: 'mali', name: 'Museo de Arte Italiano', kind: 'Nacional', district: 'Cercado de Lima', description: 'Un pabellón histórico dedicado al arte italiano y a los encuentros culturales.', image: 'https://images.unsplash.com/photo-1549490349-8643362247b5?auto=format&fit=crop&w=1200&q=85', active: true },
  { id: 'mucen', name: 'Museo Central', kind: 'Privado', district: 'Cercado de Lima', description: 'Arte, memoria y arquitectura en el centro histórico de la ciudad.', image: 'https://images.unsplash.com/photo-1561214115-f2f134cc4912?auto=format&fit=crop&w=1200&q=85', active: true },
  { id: 'mate', name: 'MATE Museo Mario Testino', kind: 'Privado', district: 'Barranco', description: 'Fotografía contemporánea y exposiciones que abren nuevas conversaciones.', image: 'https://images.unsplash.com/photo-1531058020387-3be344556be6?auto=format&fit=crop&w=1200&q=85', active: true },
  { id: 'amanoa', name: 'Museo Amano', kind: 'Privado', district: 'Miraflores', description: 'Textiles ancestrales y la memoria de las sociedades prehispánicas.', image: 'https://images.unsplash.com/photo-1577083288073-40892c0860a4?auto=format&fit=crop&w=1200&q=85', active: true },
]

export const initialSessions: VisitSession[] = [
  { id: 'ses-001', museumId: 'mal', date: '2026-11-22', time: '10:00', capacity: 80, available: 26, price: 30 },
  { id: 'ses-002', museumId: 'mal', date: '2026-11-22', time: '15:00', capacity: 80, available: 48, price: 30 },
  { id: 'ses-003', museumId: 'larco', date: '2026-11-23', time: '11:00', capacity: 45, available: 12, price: 40 },
  { id: 'ses-004', museumId: 'pachacamac', date: '2026-11-24', time: '09:30', capacity: 70, available: 35, price: 15 },
  { id: 'ses-005', museumId: 'mncp', date: '2026-11-25', time: '10:30', capacity: 60, available: 60, price: 0 },
  { id: 'ses-006', museumId: 'larco', date: '2026-11-23', time: '16:00', capacity: 45, available: 0, price: 40 },
]

export const initialReservations: Reservation[] = [
  { id: 'res-001', code: 'RIKU-84H2', visitorName: 'Valeria Torres', visitorEmail: 'valeria@ejemplo.pe', museumName: 'Museo de Arte de Lima', sessionId: 'ses-001', date: '2026-11-22', time: '10:00', quantity: 2, total: 60, status: 'Confirmada', createdAt: '2026-11-16' },
  { id: 'res-002', code: 'RIKU-12LM', visitorName: 'Valeria Torres', visitorEmail: 'valeria@ejemplo.pe', museumName: 'Museo Larco', sessionId: 'ses-003', date: '2026-11-23', time: '11:00', quantity: 1, total: 40, status: 'Pendiente', createdAt: '2026-11-16' },
]

export const initialTickets: Ticket[] = [
  { id: 'tkt-001', code: 'RK-MAL-001', reservationCode: 'RIKU-84H2', museumName: 'Museo de Arte de Lima', date: '2026-11-22', holder: 'Valeria Torres', category: 'Adulto', status: 'Vigente' },
  { id: 'tkt-002', code: 'RK-MAL-002', reservationCode: 'RIKU-84H2', museumName: 'Museo de Arte de Lima', date: '2026-11-22', holder: 'Valeria Torres', category: 'Niño', status: 'Vigente' },
]

export const initialUsers: AppUser[] = [
  { id: 'usr-001', name: 'Valeria Torres', email: 'valeria@ejemplo.pe', role: 'Visitante', active: true, joinedAt: '2026-10-14' },
  { id: 'usr-002', name: 'Camila Reyes', email: 'camila@riku.pe', role: 'Administrador', active: true, joinedAt: '2026-09-22' },
  { id: 'usr-003', name: 'Diego Flores', email: 'diego@ejemplo.pe', role: 'Visitante', active: true, joinedAt: '2026-11-02' },
]
