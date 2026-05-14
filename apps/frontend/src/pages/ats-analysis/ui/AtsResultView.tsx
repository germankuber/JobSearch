import {
  AlertTriangle,
  XCircle,
  Lightbulb,
  Shield,
  TrendingUp,
} from "lucide-react";
import {
  type AnalyzeResumeAtsResponse,
  type AtsKnockoutFail,
  type AtsCriticalGap,
  type AtsRecommendation,
  KnockoutSeverity,
  GapSeverity,
  Verdict,
} from "@/shared/api";

interface AtsResultViewProps {
  result: AnalyzeResumeAtsResponse;
}

const verdictLabels: Record<Verdict, string> = {
  [Verdict.Apply]: "Aplicá",
  [Verdict.ApplyWithCaveats]: "Aplicá con reservas",
  [Verdict.ApplyViaReferralOnly]: "Solo vía referido",
  [Verdict.Skip]: "Salteá esta oferta",
};

const verdictTone: Record<Verdict, string> = {
  [Verdict.Apply]:
    "bg-emerald-500/10 text-emerald-600 dark:text-emerald-400 border-emerald-500/30",
  [Verdict.ApplyWithCaveats]:
    "bg-amber-500/10 text-amber-700 dark:text-amber-400 border-amber-500/30",
  [Verdict.ApplyViaReferralOnly]:
    "bg-sky-500/10 text-sky-700 dark:text-sky-400 border-sky-500/30",
  [Verdict.Skip]:
    "bg-rose-500/10 text-rose-700 dark:text-rose-400 border-rose-500/30",
};

const knockoutSeverityTone: Record<KnockoutSeverity, string> = {
  [KnockoutSeverity.PossiblyNegotiable]:
    "bg-amber-500/10 text-amber-700 dark:text-amber-400",
  [KnockoutSeverity.LikelyBlocker]:
    "bg-orange-500/10 text-orange-700 dark:text-orange-400",
  [KnockoutSeverity.HardBlocker]:
    "bg-rose-500/10 text-rose-700 dark:text-rose-400",
};

const knockoutSeverityLabel: Record<KnockoutSeverity, string> = {
  [KnockoutSeverity.PossiblyNegotiable]: "Posiblemente negociable",
  [KnockoutSeverity.LikelyBlocker]: "Probable bloqueo",
  [KnockoutSeverity.HardBlocker]: "Bloqueo duro",
};

const gapSeverityTone: Record<GapSeverity, string> = {
  [GapSeverity.Minor]: "bg-slate-500/10 text-slate-600 dark:text-slate-300",
  [GapSeverity.Major]: "bg-amber-500/10 text-amber-700 dark:text-amber-400",
  [GapSeverity.Blocker]: "bg-rose-500/10 text-rose-700 dark:text-rose-400",
};

function scoreColor(score: number): string {
  if (score >= 75) return "text-emerald-600 dark:text-emerald-400";
  if (score >= 60) return "text-amber-600 dark:text-amber-400";
  if (score >= 45) return "text-orange-600 dark:text-orange-400";
  return "text-rose-600 dark:text-rose-400";
}

function scoreBarColor(score: number): string {
  if (score >= 75) return "bg-emerald-500";
  if (score >= 60) return "bg-amber-500";
  if (score >= 45) return "bg-orange-500";
  return "bg-rose-500";
}

export function AtsResultView({ result }: AtsResultViewProps) {
  const score = result.overallScore ?? 0;
  const max = result.maxScore ?? 100;
  const verdict = result.verdict ?? Verdict.ApplyWithCaveats;

  return (
    <div className="flex flex-col gap-4">
      <div className="rounded-xl border bg-card p-6">
        <div className="flex flex-wrap items-center gap-6">
          <div className="flex flex-col items-center">
            <div className={`text-5xl font-bold ${scoreColor(score)}`}>
              {score}
            </div>
            <div className="text-xs text-muted-foreground">/ {max}</div>
          </div>
          <div className="flex-1 min-w-0 space-y-2">
            <span
              className={`inline-flex items-center rounded-md border px-2.5 py-1 text-xs font-medium ${verdictTone[verdict]}`}
            >
              {verdictLabels[verdict]}
            </span>
            {result.verdictLine && (
              <p className="text-sm">{result.verdictLine}</p>
            )}
          </div>
        </div>
        <div className="mt-4 h-2 w-full overflow-hidden rounded-full bg-muted">
          <div
            className={`h-full rounded-full transition-all ${scoreBarColor(score)}`}
            style={{ width: `${Math.min(100, Math.max(0, score))}%` }}
          />
        </div>
      </div>

      <KnockoutSection fails={result.knockoutFails ?? []} />
      <GapsSection gaps={result.criticalGaps ?? []} />
      <RecommendationsSection recommendations={result.recommendations ?? []} />
    </div>
  );
}

function KnockoutSection({ fails }: { fails: AtsKnockoutFail[] }) {
  if (fails.length === 0) {
    return null;
  }

  return (
    <div className="rounded-xl border bg-card p-6">
      <div className="flex items-center gap-2 mb-3">
        <Shield className="h-4 w-4 text-rose-500" />
        <h3 className="text-sm font-semibold">
          Knockouts ({fails.length})
        </h3>
      </div>
      <div className="space-y-2">
        {fails.map((k, idx) => (
          <div
            key={idx}
            className="flex items-start gap-3 rounded-lg border bg-background p-3"
          >
            <XCircle className="mt-0.5 h-4 w-4 shrink-0 text-rose-500" />
            <div className="flex-1 min-w-0">
              <div className="flex flex-wrap items-center gap-2">
                <p className="text-sm font-medium">{k.requirement}</p>
                {k.severity && (
                  <span
                    className={`inline-flex items-center rounded-md px-2 py-0.5 text-xs ${knockoutSeverityTone[k.severity]}`}
                  >
                    {knockoutSeverityLabel[k.severity]}
                  </span>
                )}
              </div>
              {k.notes && (
                <p className="mt-1 text-xs text-muted-foreground">{k.notes}</p>
              )}
            </div>
          </div>
        ))}
      </div>
    </div>
  );
}

function GapsSection({ gaps }: { gaps: AtsCriticalGap[] }) {
  if (gaps.length === 0) {
    return null;
  }

  return (
    <div className="rounded-xl border bg-card p-6">
      <div className="flex items-center gap-2 mb-3">
        <AlertTriangle className="h-4 w-4 text-amber-500" />
        <h3 className="text-sm font-semibold">Gaps críticos</h3>
      </div>
      <div className="space-y-2">
        {gaps.map((g, idx) => (
          <div key={idx} className="rounded-lg border bg-background p-3">
            <div className="flex items-center gap-2 mb-1">
              {g.severity && (
                <span
                  className={`inline-flex items-center rounded-md px-2 py-0.5 text-xs font-medium ${gapSeverityTone[g.severity]}`}
                >
                  {g.severity}
                </span>
              )}
            </div>
            <p className="text-sm">
              <span className="font-medium">Pide:</span>{" "}
              {g.jobDescriptionWants}
            </p>
            <p className="mt-1 text-sm text-muted-foreground">
              <span className="font-medium">CV:</span> {g.cvShows}
            </p>
          </div>
        ))}
      </div>
    </div>
  );
}

function RecommendationsSection({
  recommendations,
}: {
  recommendations: AtsRecommendation[];
}) {
  if (recommendations.length === 0) {
    return null;
  }

  return (
    <div className="rounded-xl border bg-card p-6">
      <div className="flex items-center gap-2 mb-3">
        <Lightbulb className="h-4 w-4 text-primary" />
        <h3 className="text-sm font-semibold">Recomendaciones</h3>
      </div>
      <div className="space-y-2">
        {recommendations.map((r, idx) => (
          <div key={idx} className="rounded-lg border bg-background p-3">
            <div className="flex flex-wrap items-center gap-2 mb-1">
              {r.section && (
                <span className="inline-flex items-center rounded-md bg-primary/10 px-2 py-0.5 text-xs font-medium text-primary">
                  {r.section}
                </span>
              )}
              {typeof r.estimatedScoreImpact === "number" &&
                r.estimatedScoreImpact > 0 && (
                  <span className="inline-flex items-center gap-1 rounded-md bg-emerald-500/10 px-2 py-0.5 text-xs text-emerald-700 dark:text-emerald-400">
                    <TrendingUp className="h-3 w-3" />+
                    {r.estimatedScoreImpact} pts
                  </span>
                )}
            </div>
            <p className="text-sm">{r.change}</p>
          </div>
        ))}
      </div>
    </div>
  );
}
