import { useEffect, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import {
  ArcElement,
  BarElement,
  CategoryScale,
  Chart as ChartJS,
  Filler,
  Legend,
  LinearScale,
  LineElement,
  PieController,
  PointElement,
  Tooltip,
  type ChartOptions,
} from 'chart.js'
import { Bar, Line, Pie } from 'react-chartjs-2'
import { fetchAdminAnalytics, fetchAdminDashboard, type AnalyticsChart, type AnalyticsMetric, type AnalyticsScope } from '../../api/riku-api'
import { Icon, type IconName } from '../../components/ui/Icon'
import { downloadAnalyticsReport, type AnalyticsPeriod as ReportPeriod } from './analytics-reports'

ChartJS.register(CategoryScale, LinearScale, BarElement, ArcElement, LineElement, PieController, PointElement, Filler, Tooltip, Legend)

type Period = 7 | 30 | 90

const scopeLabels: Record<AnalyticsScope, { title: string; description: string; metrics: Record<string, string>; icon: IconName }> = {
  museums: { title: 'Estadísticas de museos', description: 'Demanda, ventas, ingresos y ocupación del catálogo.', icon: 'museum', metrics: { activeMuseums: 'Museos activos', reservations: 'Reservas', ticketsSold: 'Entradas vendidas', revenue: 'Ingresos', occupancy: 'Ocupación' } },
  sessions: { title: 'Estadísticas de horarios', description: 'Capacidad, cupos reservados y comportamiento diario.', icon: 'calendar', metrics: { scheduled: 'Sesiones programadas', capacity: 'Capacidad', reserved: 'Cupos reservados', occupancy: 'Ocupación promedio' } },
  prices: { title: 'Estadísticas de tarifas', description: 'Precios vigentes, cambios y distribución por rangos.', icon: 'ticket', metrics: { activeTypes: 'Tipos activos', freePrices: 'Tarifas gratuitas', averagePrice: 'Precio promedio', priceChanges: 'Cambios de precio' } },
  reservations: { title: 'Estadísticas de reservas', description: 'Conversión, ingresos, estados y tipos de entrada.', icon: 'receipt', metrics: { total: 'Reservas', confirmed: 'Confirmadas', confirmationRate: 'Tasa de confirmación', revenue: 'Ingresos' } },
  users: { title: 'Estadísticas de usuarios', description: 'Registros, actividad y visitantes con reservas.', icon: 'users', metrics: { visitors: 'Visitantes', newVisitors: 'Nuevos registros', activeAccounts: 'Cuentas activas', withReservations: 'Con reservas' } },
}

export default function AdminAnalyticsPanel({ period, scope }: { period: Period; scope?: AnalyticsScope }) {
  return scope ? <AnalyticsModule period={period} scope={scope} /> : <AnalyticsOverview period={period} />
}

export function AnalyticsOverview({ period }: { period: Period }) {
  const navigate = useNavigate()
  const state = useAnalyticsRequest(() => fetchAdminDashboard(period), `dashboard-${period}`)

  if (state.loading) return <AnalyticsLoading />
  if (state.error) return <AnalyticsError message={state.error} retry={state.retry} />
  if (!state.data) return null

  return <div className="riku-admin-stagger">
    <Header actions={<ReportActions dashboard={state.data} period={period} />} title="Panel general" description={`Lectura ejecutiva del periodo ${periodLabel(period).toLowerCase()}, comparada con el periodo anterior.`} />
    <div className="grid gap-4 md:grid-cols-2 xl:grid-cols-3">
      {state.data.modules.map((module) => <article className="riku-analytics-card rounded-2xl border border-stone-200 bg-white p-5 shadow-sm" key={module.scope}>
        <div className="flex items-center justify-between"><span className="grid h-10 w-10 place-items-center rounded-xl bg-emerald-50 text-emerald-950"><Icon name={scopeLabels[module.scope].icon} /></span><Change metric={module.primary} /></div>
        <p className="mt-5 text-sm font-bold text-stone-500">{module.title}</p>
        <strong className="mt-1 block font-display text-3xl text-emerald-950">{formatMetric(module.primary)}</strong>
        <p className="mt-2 text-xs text-stone-500">Referencia: {formatMetric(module.secondary)}</p>
        <button className="mt-5 text-sm font-extrabold text-terracotta hover:underline" onClick={() => navigate(`${module.path}?vista=estadisticas&periodo=${period}`)} type="button">Ver estadísticas →</button>
      </article>)}
    </div>
    {(state.data.charts ?? []).length ? <section aria-label="Gráficos del resumen" className="mt-6 grid gap-5 xl:grid-cols-2">{(state.data.charts ?? []).map((chart) => <ChartCard chart={chart} key={chart.key} priority />)}</section> : <SummaryChartsPending />}
  </div>
}

export function AnalyticsModule({ scope, period }: { scope: AnalyticsScope; period: Period }) {
  const state = useAnalyticsRequest(() => fetchAdminAnalytics(scope, period), `${scope}-${period}`)
  const labels = scopeLabels[scope]

  if (state.loading) return <AnalyticsLoading />
  if (state.error) return <AnalyticsError message={state.error} retry={state.retry} />
  if (!state.data) return null
  const hasData = state.data.charts.some((chart) => chart.points.length > 0)

  return <div className="riku-admin-stagger">
    <Header actions={<ReportActions period={period} scope={scope} />} title={labels.title} description={`${labels.description} Periodo: ${state.data.period.from} al ${state.data.period.to}.`} />
    <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
      {Object.entries(state.data.metrics).map(([key, metric]) => <MetricCard key={key} label={labels.metrics[key] ?? key} metric={metric} icon={labels.icon} />)}
    </div>
    {!hasData ? <EmptyAnalytics /> : <div className="mt-6 grid gap-5 xl:grid-cols-2">{state.data.charts.map((chart) => <ChartCard chart={chart} key={chart.key} />)}</div>}
  </div>
}

function useAnalyticsRequest<T>(loader: () => Promise<T>, requestKey: string) {
  const [state, setState] = useState<{ key: string; data: T | null; error: string | null }>({ key: '', data: null, error: null })
  const [attempt, setAttempt] = useState(0)
  const activeKey = `${requestKey}-${attempt}`

  useEffect(() => {
    let active = true
    loader()
      .then((value) => { if (active) setState({ key: activeKey, data: value, error: null }) })
      .catch((cause: unknown) => { if (active) setState({ key: activeKey, data: null, error: cause instanceof Error ? cause.message : 'No fue posible cargar las estadísticas.' }) })
    return () => { active = false }
    // The request key represents the stable primitive inputs captured by loader.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [requestKey, attempt])

  return { data: state.key === activeKey ? state.data : null, loading: state.key !== activeKey, error: state.key === activeKey ? state.error : null, retry: () => setAttempt((value) => value + 1) }
}

function Header({ title, description, actions }: { title: string; description: string; actions?: React.ReactNode }) {
  return <div className="mb-6 flex flex-wrap items-end justify-between gap-4"><div><p className="text-xs font-extrabold uppercase tracking-[.2em] text-terracotta">Analítica</p><h1 className="mt-2 font-display text-4xl text-emerald-950">{title}</h1><p className="mt-2 max-w-2xl text-sm text-stone-500">{description}</p></div>{actions}</div>
}

function MetricCard({ label, metric, icon }: { label: string; metric: AnalyticsMetric; icon: IconName }) {
  return <article className="riku-analytics-card rounded-2xl border border-stone-200 bg-white p-5 shadow-sm"><div className="flex items-center justify-between"><span className="grid h-9 w-9 place-items-center rounded-xl bg-stone-100 text-emerald-950"><Icon name={icon} size={18} /></span><Change metric={metric} /></div><p className="mt-5 text-sm text-stone-500">{label}</p><strong className="mt-1 block font-display text-3xl text-emerald-950">{formatMetric(metric)}</strong><p className="mt-1 text-xs text-stone-400">Periodo anterior: {formatValue(metric.previous, metric.format)}</p></article>
}

function Change({ metric }: { metric: AnalyticsMetric }) {
  // ASP.NET Core can omit nullable properties when serializing `null`.
  // Both null and undefined mean there is no comparable prior-period value.
  const change = metric.changePercentage ?? null
  const text = change === null ? 'Nuevo' : `${change > 0 ? '+' : ''}${change.toLocaleString('es-PE')}%`
  const color = change === null || change === 0 ? 'bg-stone-100 text-stone-600' : change > 0 ? 'bg-emerald-100 text-emerald-800' : 'bg-red-100 text-red-700'
  const direction = change === null || change === 0 ? '•' : change > 0 ? '↑' : '↓'
  return <span aria-label={`Variación frente al periodo anterior: ${text}`} className={`inline-flex items-center gap-1 rounded-full px-2.5 py-1 text-xs font-extrabold ${color}`}><span aria-hidden="true" className={change && change !== 0 ? 'riku-metric-arrow' : ''}>{direction}</span>{text}</span>
}

function ChartCard({ chart, priority = false }: { chart: AnalyticsChart; priority?: boolean }) {
  const reducedMotion = typeof window !== 'undefined' && window.matchMedia('(prefers-reduced-motion: reduce)').matches
  const labels = chart.points.map((point) => point.label)
  const palette = ['#064e3b', '#c66a4f', '#e8b44f', '#5f8f7b', '#9f7aea', '#64748b']
  const secondaryLabel = secondaryMetricLabel(chart.key)
  const data = { labels, datasets: [{ label: primaryMetricLabel(chart.key), data: chart.points.map((point) => point.value), backgroundColor: chart.kind === 'doughnut' ? palette : '#c66a4f', borderColor: chart.kind === 'doughnut' ? '#fff' : chart.kind === 'line' ? '#064e3b' : '#9e4738', borderWidth: chart.kind === 'doughnut' ? 4 : chart.kind === 'line' ? 3 : 1, hoverOffset: chart.kind === 'doughnut' ? 12 : 0, pointBackgroundColor: '#c66a4f', pointBorderColor: '#fff', pointBorderWidth: 2, borderRadius: chart.kind === 'bar' ? 8 : 0, fill: chart.kind === 'line', tension: chart.kind === 'line' ? .38 : 0 }, ...(chart.points.some((point) => point.secondaryValue !== null) && secondaryLabel ? [{ label: secondaryLabel, data: chart.points.map((point) => point.secondaryValue ?? 0), backgroundColor: '#e8b44f', borderColor: '#b7791f', borderWidth: 2, borderRadius: chart.kind === 'bar' ? 8 : 0, tension: .38 }] : [])] }
  const common = { responsive: true, maintainAspectRatio: false, animation: reducedMotion ? false as const : { duration: 600, easing: 'easeOutQuart' as const }, plugins: { legend: { position: 'bottom' as const, labels: { usePointStyle: true, boxWidth: 8, padding: 18 } }, tooltip: { padding: 12, cornerRadius: 10, displayColors: true } } }
  const cartesian = { ...common, indexAxis: chart.kind === 'bar' ? 'y' as const : 'x' as const, scales: { x: { grid: { display: chart.kind === 'line' }, ticks: { color: '#78716c' } }, y: { beginAtZero: true, grid: { color: '#eeeae5' }, ticks: { color: '#78716c', precision: 0 } } } }
  const accessibility = { role: 'img', 'aria-label': `${chart.title}. La tabla desplegable contiene los mismos datos.` }
  const hasSecondary = Boolean(secondaryLabel && chart.points.some((point) => point.secondaryValue !== null))

  return <article className={`riku-analytics-chart min-w-0 rounded-3xl border border-stone-200 bg-white p-5 shadow-sm ${priority ? 'xl:col-span-1' : ''}`}><div className="flex items-start justify-between gap-4"><div><p className="text-xs font-extrabold uppercase tracking-[.16em] text-terracotta">{chart.kind === 'line' ? 'Tendencia' : chart.kind === 'bar' ? 'Comparativa' : 'Distribución'}</p><h2 className="mt-1 font-display text-2xl text-emerald-950">{chart.title}</h2></div><span className="rounded-full bg-stone-100 px-2.5 py-1 text-xs font-bold text-stone-500">{chart.points.length} registros</span></div><div className="relative mt-5 h-80 min-w-0">{chart.kind === 'bar' ? <Bar {...accessibility} data={data} options={cartesian as ChartOptions<'bar'>} /> : chart.kind === 'line' ? <Line {...accessibility} data={data} options={cartesian as ChartOptions<'line'>} /> : <Pie {...accessibility} data={data} options={{ ...common, plugins: { ...common.plugins, legend: { position: 'top', labels: { usePointStyle: true, boxWidth: 9, padding: 16 } } } } as ChartOptions<'pie'>} />}</div><details className="mt-4 rounded-xl bg-stone-50 p-3"><summary className="cursor-pointer text-sm font-bold text-emerald-950">Ver datos en tabla</summary><div className="mt-3 overflow-x-auto" role="region" aria-label={`Tabla de ${chart.title}`}><table className="w-full text-left text-sm"><caption className="sr-only">Datos de {chart.title}</caption><thead><tr><th className="py-2 pr-4" scope="col">Categoría</th><th className="py-2 pr-4" scope="col">{primaryMetricLabel(chart.key)}</th>{hasSecondary ? <th className="py-2" scope="col">{secondaryLabel}</th> : null}</tr></thead><tbody>{chart.points.map((point) => <tr className="border-t border-stone-200" key={point.label}><th className="py-2 pr-4 font-medium" scope="row">{point.label}</th><td className="py-2 pr-4">{point.value.toLocaleString('es-PE')}</td>{hasSecondary ? <td className="py-2">{point.secondaryValue?.toLocaleString('es-PE') ?? '—'}</td> : null}</tr>)}</tbody></table></div></details></article>
}

function primaryMetricLabel(key: string) { return ({ ranking: 'Reservas', trend: 'Sesiones', daily: 'Reservas', reservationTrend: 'Reservas', museumAverage: 'Precio promedio' } as Record<string, string>)[key] ?? 'Cantidad' }
function secondaryMetricLabel(key: string) { return ({ ranking: 'Ingresos (PEN)', trend: 'Cupos reservados', daily: 'Ingresos (PEN)', reservationTrend: 'Ingresos (PEN)' } as Record<string, string>)[key] }

function ReportActions({ period, scope, dashboard }: { period: Period; scope?: AnalyticsScope; dashboard?: Parameters<typeof downloadAnalyticsReport>[3] }) {
  const [exporting, setExporting] = useState<'pdf' | 'excel' | null>(null)
  const generate = async (format: 'pdf' | 'excel') => { setExporting(format); try { await downloadAnalyticsReport(format, period as ReportPeriod, scope, dashboard) } catch (cause) { window.alert(cause instanceof Error ? cause.message : 'No se pudo generar el reporte.') } finally { setExporting(null) } }
  return <div aria-label="Generar reporte" className="flex flex-wrap gap-2"><button className="rounded-full border border-emerald-900 px-4 py-2.5 text-sm font-extrabold text-emerald-950 hover:bg-emerald-50 disabled:opacity-60" disabled={exporting !== null} onClick={() => void generate('excel')} type="button">{exporting === 'excel' ? 'Generando…' : 'Excel'}</button><button className="rounded-full bg-emerald-950 px-4 py-2.5 text-sm font-extrabold text-white hover:bg-emerald-800 disabled:opacity-60" disabled={exporting !== null} onClick={() => void generate('pdf')} type="button">{exporting === 'pdf' ? 'Generando…' : 'PDF'}</button></div>
}

function AnalyticsLoading() { return <div aria-live="polite" className="grid gap-4 sm:grid-cols-2"><span className="sr-only">Cargando estadísticas</span>{[1, 2, 3, 4].map((item) => <div className="h-36 animate-pulse rounded-2xl bg-white" key={item} />)}</div> }
function AnalyticsError({ message, retry }: { message: string; retry: () => void }) { return <div className="rounded-2xl border border-red-200 bg-red-50 p-6" role="alert"><h2 className="font-display text-2xl text-red-900">No se pudieron cargar las estadísticas</h2><p className="mt-2 text-sm text-red-700">{message}</p><button className="mt-4 rounded-full bg-red-700 px-4 py-2 text-sm font-bold text-white" onClick={retry} type="button">Reintentar</button></div> }
function EmptyAnalytics() { return <div className="mt-6 rounded-2xl border border-dashed border-stone-300 bg-white p-10 text-center"><h2 className="font-display text-2xl text-emerald-950">Sin datos en este periodo</h2><p className="mt-2 text-sm text-stone-500">Prueba un periodo mayor o registra actividad para visualizar tendencias.</p></div> }
function SummaryChartsPending() { return <div className="mt-6 rounded-2xl border border-amber-200 bg-amber-50 p-6 text-sm text-amber-950" role="status"><strong className="block font-display text-2xl">Gráficos disponibles tras reiniciar la API</strong><p className="mt-2">La instancia actual del backend todavía usa el contrato anterior del resumen. Reinicia la API para recibir la tendencia y distribución de reservas.</p></div> }
function formatMetric(metric: AnalyticsMetric) { return formatValue(metric.current, metric.format) }
function formatValue(value: number, format: AnalyticsMetric['format']) { return format === 'currency' ? new Intl.NumberFormat('es-PE', { style: 'currency', currency: 'PEN' }).format(value) : format === 'percent' ? `${value.toLocaleString('es-PE')}%` : value.toLocaleString('es-PE') }
function periodLabel(period: Period) { return period === 7 ? 'Semanal' : period === 30 ? 'Mensual' : 'Anual' }

export type { Period }
