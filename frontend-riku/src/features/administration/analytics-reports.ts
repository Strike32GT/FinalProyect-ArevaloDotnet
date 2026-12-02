import { fetchAdminAnalytics, type AnalyticsMetric, type AnalyticsResponse, type AnalyticsScope, type DashboardAnalytics } from '../../api/riku-api'

export type AnalyticsPeriod = 7 | 30 | 90
type ReportSection = { title: string; metrics: Record<string, AnalyticsMetric>; charts: AnalyticsResponse['charts'] }

const labels: Record<AnalyticsScope, Record<string, string>> = {
  museums: { activeMuseums: 'Museos activos', reservations: 'Reservas', ticketsSold: 'Entradas vendidas', revenue: 'Ingresos', occupancy: 'Ocupación' },
  sessions: { scheduled: 'Sesiones programadas', capacity: 'Capacidad', reserved: 'Cupos reservados', occupancy: 'Ocupación promedio' },
  prices: { activeTypes: 'Tipos activos', freePrices: 'Tarifas gratuitas', averagePrice: 'Precio promedio', priceChanges: 'Cambios de precio' },
  reservations: { total: 'Reservas', confirmed: 'Confirmadas', confirmationRate: 'Tasa de confirmación', revenue: 'Ingresos' },
  users: { visitors: 'Visitantes', newVisitors: 'Nuevos registros', activeAccounts: 'Cuentas activas', withReservations: 'Con reservas' },
}
const scopeTitles: Record<AnalyticsScope, string> = { museums: 'Museos', sessions: 'Horarios', prices: 'Tarifas', reservations: 'Reservas', users: 'Usuarios' }

export async function downloadAnalyticsReport(format: 'pdf' | 'excel', period: AnalyticsPeriod, scope?: AnalyticsScope, dashboard?: DashboardAnalytics) {
  const payload = await loadReport(period, scope, dashboard)
  if (format === 'pdf') await downloadPdf(payload, period)
  else downloadSpreadsheet(payload, period)
}

async function loadReport(period: AnalyticsPeriod, scope?: AnalyticsScope, dashboard?: DashboardAnalytics) {
  if (scope) {
    const data = await fetchAdminAnalytics(scope, period)
    return { title: scopeTitles[scope], sections: [toSection(scope, data)] }
  }

  const summary = dashboard ?? await (await import('../../api/riku-api')).fetchAdminDashboard(period)
  const scopes: AnalyticsScope[] = ['museums', 'sessions', 'prices', 'reservations', 'users']
  const modules = await Promise.all(scopes.map((item) => fetchAdminAnalytics(item, period)))
  const summaryMetrics = Object.fromEntries(summary.modules.map((item) => [item.title, item.primary]))
  return { title: 'Resumen administrativo', sections: [{ title: 'Resumen', metrics: summaryMetrics, charts: summary.charts ?? [] }, ...modules.map((item, index) => toSection(scopes[index], item))] }
}

function toSection(scope: AnalyticsScope, data: AnalyticsResponse): ReportSection { return { title: scopeTitles[scope], metrics: data.metrics, charts: data.charts } }

async function downloadPdf(payload: { title: string; sections: ReportSection[] }, period: AnalyticsPeriod) {
  // PDF generation is only needed after an explicit user action. Keeping these
  // libraries behind a dynamic import preserves the lightweight analytics view.
  const [{ jsPDF }, { default: autoTable }] = await Promise.all([import('jspdf'), import('jspdf-autotable')])
  const document = new jsPDF({ unit: 'pt', format: 'a4' })
  payload.sections.forEach((section, sectionIndex) => {
    if (sectionIndex) document.addPage()
    document.setFont('helvetica', 'bold')
    document.setFontSize(18)
    document.setTextColor(6, 78, 59)
    document.text(`Riku · ${section.title}`, 42, 48)
    document.setFont('helvetica', 'normal')
    document.setFontSize(10)
    document.setTextColor(87, 83, 78)
    document.text(`Reporte ${periodName(period)} · generado el ${new Intl.DateTimeFormat('es-PE', { dateStyle: 'long' }).format(new Date())}`, 42, 68)
    autoTable(document, { startY: 88, head: [['Indicador', 'Actual', 'Periodo anterior', 'Variación']], body: Object.entries(section.metrics).map(([key, metric]) => [metricLabel(key), formatMetric(metric), formatMetric({ ...metric, current: metric.previous }), metric.changePercentage == null ? 'Nuevo' : `${metric.changePercentage > 0 ? '+' : ''}${metric.changePercentage}%`]), headStyles: { fillColor: [6, 78, 59] }, styles: { fontSize: 9 } })
    let y = ((document as unknown as { lastAutoTable?: { finalY: number } }).lastAutoTable?.finalY ?? 88) + 24
    section.charts.forEach((chart) => {
      if (y > 700) { document.addPage(); y = 48 }
      document.setFont('helvetica', 'bold'); document.setFontSize(12); document.setTextColor(6, 78, 59); document.text(chart.title, 42, y); y += 8
      autoTable(document, { startY: y, head: [['Categoría', primaryLabel(chart.key), secondaryLabel(chart.key)]], body: chart.points.map((point) => [point.label, point.value.toLocaleString('es-PE'), point.secondaryValue?.toLocaleString('es-PE') ?? '—']), headStyles: { fillColor: [191, 104, 79] }, styles: { fontSize: 8 } })
      y = ((document as unknown as { lastAutoTable?: { finalY: number } }).lastAutoTable?.finalY ?? y) + 20
    })
  })
  document.save(`riku-${fileName(payload.title)}-${periodName(period).toLowerCase()}.pdf`)
}

function downloadSpreadsheet(payload: { title: string; sections: ReportSection[] }, period: AnalyticsPeriod) {
  const sheets = payload.sections.map((section) => `<Worksheet ss:Name="${escapeXml(sheetName(section.title))}"><Table>${metricsRows(section)}${chartsRows(section)}</Table></Worksheet>`).join('')
  const xml = `<?xml version="1.0"?><Workbook xmlns="urn:schemas-microsoft-com:office:spreadsheet" xmlns:ss="urn:schemas-microsoft-com:office:spreadsheet"><DocumentProperties xmlns="urn:schemas-microsoft-com:office:office"><Title>${escapeXml(payload.title)}</Title><Author>Riku</Author></DocumentProperties><Styles><Style ss:ID="header"><Font ss:Bold="1" ss:Color="#FFFFFF"/><Interior ss:Color="#064E3B" ss:Pattern="Solid"/></Style><Style ss:ID="subheader"><Font ss:Bold="1" ss:Color="#FFFFFF"/><Interior ss:Color="#BF684F" ss:Pattern="Solid"/></Style></Styles>${sheets}</Workbook>`
  const url = URL.createObjectURL(new Blob([xml], { type: 'application/vnd.ms-excel;charset=utf-8' }))
  const link = document.createElement('a'); link.href = url; link.download = `riku-${fileName(payload.title)}-${periodName(period).toLowerCase()}.xls`; link.click(); URL.revokeObjectURL(url)
}

function metricsRows(section: ReportSection) { return `<Row><Cell ss:StyleID="header"><Data ss:Type="String">${escapeXml(section.title)}</Data></Cell></Row><Row><Cell ss:StyleID="subheader"><Data ss:Type="String">Indicador</Data></Cell><Cell ss:StyleID="subheader"><Data ss:Type="String">Actual</Data></Cell><Cell ss:StyleID="subheader"><Data ss:Type="String">Periodo anterior</Data></Cell><Cell ss:StyleID="subheader"><Data ss:Type="String">Variación</Data></Cell></Row>${Object.entries(section.metrics).map(([key, metric]) => `<Row><Cell><Data ss:Type="String">${escapeXml(metricLabel(key))}</Data></Cell><Cell><Data ss:Type="String">${escapeXml(formatMetric(metric))}</Data></Cell><Cell><Data ss:Type="String">${escapeXml(formatMetric({ ...metric, current: metric.previous }))}</Data></Cell><Cell><Data ss:Type="String">${escapeXml(metric.changePercentage == null ? 'Nuevo' : `${metric.changePercentage}%`)}</Data></Cell></Row>`).join('')}` }
function chartsRows(section: ReportSection) { return section.charts.flatMap((chart) => [`<Row><Cell ss:StyleID="header"><Data ss:Type="String">${escapeXml(chart.title)}</Data></Cell></Row>`, `<Row><Cell ss:StyleID="subheader"><Data ss:Type="String">Categoría</Data></Cell><Cell ss:StyleID="subheader"><Data ss:Type="String">${primaryLabel(chart.key)}</Data></Cell><Cell ss:StyleID="subheader"><Data ss:Type="String">${secondaryLabel(chart.key)}</Data></Cell></Row>`, ...chart.points.map((point) => `<Row><Cell><Data ss:Type="String">${escapeXml(point.label)}</Data></Cell><Cell><Data ss:Type="Number">${point.value}</Data></Cell><Cell><Data ss:Type="String">${point.secondaryValue?.toString() ?? ''}</Data></Cell></Row>`)]).join('') }
function primaryLabel(key: string) { return ({ ranking: 'Reservas', trend: 'Sesiones', daily: 'Reservas', reservationTrend: 'Reservas', museumAverage: 'Precio promedio' } as Record<string, string>)[key] ?? 'Cantidad' }
function secondaryLabel(key: string) { return ({ ranking: 'Ingresos (PEN)', trend: 'Cupos reservados', daily: 'Ingresos (PEN)', reservationTrend: 'Ingresos (PEN)' } as Record<string, string>)[key] ?? 'Dato adicional' }
function formatMetric(metric: AnalyticsMetric) { return metric.format === 'currency' ? new Intl.NumberFormat('es-PE', { style: 'currency', currency: 'PEN' }).format(metric.current) : metric.format === 'percent' ? `${metric.current.toLocaleString('es-PE')}%` : metric.current.toLocaleString('es-PE') }
function metricLabel(key: string) { return Object.values(labels).map((group) => group[key]).find(Boolean) ?? key }
function periodName(period: AnalyticsPeriod) { return period === 7 ? 'Semanal' : period === 30 ? 'Mensual' : 'Anual' }
function fileName(value: string) { return value.normalize('NFD').replace(/[\u0300-\u036f]/g, '').toLowerCase().replace(/[^a-z0-9]+/g, '-') }
function sheetName(value: string) { return value.slice(0, 31).replace(/[\\/*?:[\]]/g, '-') }
function escapeXml(value: string) { return value.replace(/[<>&'"]/g, (character) => ({ '<': '&lt;', '>': '&gt;', '&': '&amp;', "'": '&apos;', '"': '&quot;' })[character]!) }
