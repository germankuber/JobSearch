import { useState } from "react";
import { Search, Loader2, Zap, Filter, MousePointerClick } from "lucide-react";
import { Button, Slider } from "@/shared/ui";
import {
  apiClient,
  ExtractKeywordsQuery,
  ExtractKeywordsResponse,
  SearchByKeywordsCommand,
  SimilarQuestionByKeywordsDto,
} from "@/shared/api";
import { KeywordSelectorPopup } from "@/pages/configurations/questions/ui/KeywordSelectorPopup";

interface FuzzyMatchResult {
  questionId: string;
  questionText: string;
  answer: string | null;
  status: string;
  score: number;
  tokenSetScore: number;
  tokenSortScore: number;
  partialScore: number;
}

interface FuzzyResponse {
  inputText: string;
  threshold: number;
  matches: FuzzyMatchResult[];
}

export function FuzzyTestPage() {
  const [inputText, setInputText] = useState("");
  const [threshold, setThreshold] = useState(70);
  const [loading, setLoading] = useState(false);
  const [results, setResults] = useState<FuzzyResponse | null>(null);
  const [error, setError] = useState<string | null>(null);

  // Keyword extraction state
  const [extractingKeywords, setExtractingKeywords] = useState(false);
  const [keywordsResult, setKeywordsResult] = useState<ExtractKeywordsResponse | null>(null);

  // Keyword selector popup state
  const [keywordPopupOpen, setKeywordPopupOpen] = useState(false);
  const [searchingWithKeywords, setSearchingWithKeywords] = useState(false);
  const [keywordSearchResults, setKeywordSearchResults] = useState<SimilarQuestionByKeywordsDto[]>([]);

  const handleSearch = async () => {
    if (!inputText.trim()) return;

    setLoading(true);
    setError(null);

    try {
      const params = new URLSearchParams({
        inputText: inputText,
        threshold: threshold.toString(),
      });
      const response = await fetch(`/api/fuzzy-matching/test?${params}`);
      if (!response.ok) throw new Error("Error al buscar");
      const data = await response.json();
      setResults(data);
    } catch (err) {
      setError("Error al realizar la búsqueda");
      console.error(err);
    } finally {
      setLoading(false);
    }
  };

  const handleExtractKeywords = async () => {
    if (!inputText.trim()) return;

    setExtractingKeywords(true);
    setKeywordsResult(null);

    try {
      const query = new ExtractKeywordsQuery({ text: inputText, language: "en" });
      const data = await apiClient.extractKeywords(query);
      setKeywordsResult(data);
    } catch (err) {
      setError("Error al extraer keywords");
      console.error(err);
    } finally {
      setExtractingKeywords(false);
    }
  };

  const handleOpenKeywordSelector = () => {
    if (!inputText.trim()) return;
    setKeywordSearchResults([]);
    setKeywordPopupOpen(true);
  };

  const handleKeywordSearch = async (keywords: string[]) => {
    setSearchingWithKeywords(true);
    try {
      const command = new SearchByKeywordsCommand({
        keywords,
        threshold,
      });
      const response = await apiClient.searchByKeywords(command);
      setKeywordSearchResults(response.similarQuestions || []);
      setKeywordPopupOpen(false);
    } catch (err) {
      setError("Error al buscar por keywords");
      console.error(err);
    } finally {
      setSearchingWithKeywords(false);
    }
  };

  const getScoreColor = (score: number) => {
    if (score >= 90) return "text-green-500";
    if (score >= 80) return "text-emerald-500";
    if (score >= 70) return "text-yellow-500";
    return "text-orange-500";
  };

  const getScoreBg = (score: number) => {
    if (score >= 90) return "bg-green-500/20";
    if (score >= 80) return "bg-emerald-500/20";
    if (score >= 70) return "bg-yellow-500/20";
    return "bg-orange-500/20";
  };

  return (
    <div className="flex flex-col gap-6 max-w-5xl">
      <div className="flex items-center gap-3">
        <div className="flex h-10 w-10 items-center justify-center rounded-lg bg-primary/20">
          <Zap className="h-5 w-5 text-primary" />
        </div>
        <div>
          <h1 className="text-2xl font-bold">Fuzzy Matching Test</h1>
          <p className="text-sm text-muted-foreground">
            Prueba el algoritmo de matching para encontrar preguntas similares
          </p>
        </div>
      </div>

      {/* Search input */}
      <div className="rounded-xl border bg-card p-6 space-y-4">
        <div className="space-y-2">
          <label className="text-sm font-medium">Texto de búsqueda</label>
          <textarea
            value={inputText}
            onChange={(e) => setInputText(e.target.value)}
            placeholder="Ej: Are you authorized to work in the United States?"
            rows={2}
            className="w-full rounded-lg border border-border bg-input px-4 py-3 text-foreground placeholder:text-muted-foreground focus:border-primary focus:outline-none focus:ring-2 focus:ring-primary/30 resize-none"
          />
        </div>

        <div className="space-y-2">
          <div className="flex items-center justify-between">
            <label className="text-sm font-medium">Threshold mínimo</label>
            <span className="text-sm font-mono text-primary">{threshold}%</span>
          </div>
          <Slider
            value={threshold}
            onChange={setThreshold}
            min={30}
            max={100}
            step={5}
            showValue={false}
          />
          <p className="text-xs text-muted-foreground">
            Solo muestra resultados con score mayor o igual a este valor
          </p>
        </div>

        <div className="flex flex-wrap gap-3">
          <Button onClick={handleSearch} disabled={loading || !inputText.trim()}>
            {loading ? (
              <Loader2 className="h-4 w-4 animate-spin mr-2" />
            ) : (
              <Search className="h-4 w-4 mr-2" />
            )}
            Buscar similares
          </Button>

          <Button
            variant="outline"
            onClick={handleExtractKeywords}
            disabled={extractingKeywords || !inputText.trim()}
          >
            {extractingKeywords ? (
              <Loader2 className="h-4 w-4 animate-spin mr-2" />
            ) : (
              <Filter className="h-4 w-4 mr-2" />
            )}
            Extraer Keywords
          </Button>

          <Button
            variant="secondary"
            onClick={handleOpenKeywordSelector}
            disabled={!inputText.trim()}
          >
            <MousePointerClick className="h-4 w-4 mr-2" />
            Seleccionar Keywords
          </Button>
        </div>

        {/* Keywords Result */}
        {keywordsResult && (
          <div className="rounded-lg border border-primary/30 bg-primary/5 p-4 space-y-2">
            <p className="text-sm text-muted-foreground">
              <span className="font-medium">Original:</span> {keywordsResult.originalText}
            </p>
            <p className="text-sm">
              <span className="font-medium text-primary">Keywords:</span>{" "}
              <span className="font-mono bg-primary/10 px-2 py-0.5 rounded">
                {keywordsResult.keywords || "(vacío)"}
              </span>
            </p>
          </div>
        )}
      </div>

      {error && (
        <div className="rounded-xl border border-destructive bg-destructive/10 p-4">
          <p className="text-destructive">{error}</p>
        </div>
      )}

      {/* Keyword Search Results */}
      {keywordSearchResults.length > 0 && (
        <div className="space-y-4">
          <div className="flex items-center justify-between">
            <h2 className="text-lg font-semibold">
              Resultados por Keywords ({keywordSearchResults.length})
            </h2>
            <Button variant="ghost" size="sm" onClick={() => setKeywordSearchResults([])}>
              Limpiar
            </Button>
          </div>

          <div className="space-y-3">
            {keywordSearchResults.map((match) => (
              <div
                key={match.id}
                className="rounded-xl border bg-card p-4 space-y-2"
              >
                <div className="flex items-start justify-between gap-4">
                  <p className="font-medium text-foreground flex-1">
                    {match.questionText}
                  </p>
                  <div className="flex items-center gap-2">
                    <span
                      className={`inline-flex items-center rounded-full px-2 py-0.5 text-xs font-medium ${
                        match.status === "Answered"
                          ? "bg-green-500/10 text-green-500"
                          : "bg-orange-500/10 text-orange-500"
                      }`}
                    >
                      {match.status}
                    </span>
                    <div className={`rounded-full px-3 py-1 ${getScoreBg(match.similarityScore || 0)}`}>
                      <span className={`text-sm font-bold ${getScoreColor(match.similarityScore || 0)}`}>
                        {match.similarityScore}%
                      </span>
                    </div>
                  </div>
                </div>
                {match.currentAnswer && (
                  <div className="text-sm text-muted-foreground bg-muted/50 rounded-lg p-2">
                    <span className="font-medium">Respuesta:</span> {match.currentAnswer}
                  </div>
                )}
              </div>
            ))}
          </div>
        </div>
      )}

      {/* Results */}
      {results && (
        <div className="space-y-4">
          <div className="flex items-center justify-between">
            <h2 className="text-lg font-semibold">
              Resultados ({results.matches.length})
            </h2>
            <span className="text-sm text-muted-foreground">
              Threshold: {results.threshold}%
            </span>
          </div>

          {results.matches.length === 0 ? (
            <div className="rounded-xl border bg-card p-6 text-center text-muted-foreground">
              No se encontraron coincidencias con threshold {threshold}%
            </div>
          ) : (
            <div className="space-y-3">
              {results.matches.map((match) => (
                <div
                  key={match.questionId}
                  className="rounded-xl border bg-card p-4 space-y-3"
                >
                  <div className="flex items-start justify-between gap-4">
                    <p className="font-medium text-foreground flex-1">
                      {match.questionText}
                    </p>
                    <span
                      className={`inline-flex items-center rounded-full px-2 py-0.5 text-xs font-medium ${
                        match.status === "Answered"
                          ? "bg-green-500/10 text-green-500"
                          : "bg-orange-500/10 text-orange-500"
                      }`}
                    >
                      {match.status}
                    </span>
                  </div>

                  {match.answer && (
                    <div className="text-sm text-muted-foreground bg-muted/50 rounded-lg p-2">
                      <span className="font-medium">Respuesta:</span> {match.answer}
                    </div>
                  )}

                  {/* Scores */}
                  <div className="flex flex-wrap gap-2">
                    <div
                      className={`rounded-lg px-3 py-1.5 ${getScoreBg(
                        match.tokenSetScore
                      )}`}
                    >
                      <span className="text-xs text-muted-foreground">TokenSet: </span>
                      <span className={`text-sm font-bold ${getScoreColor(match.tokenSetScore)}`}>
                        {match.tokenSetScore}%
                      </span>
                    </div>
                    <div
                      className={`rounded-lg px-3 py-1.5 ${getScoreBg(
                        match.tokenSortScore
                      )}`}
                    >
                      <span className="text-xs text-muted-foreground">TokenSort: </span>
                      <span className={`text-sm font-bold ${getScoreColor(match.tokenSortScore)}`}>
                        {match.tokenSortScore}%
                      </span>
                    </div>
                    <div
                      className={`rounded-lg px-3 py-1.5 ${getScoreBg(match.partialScore)}`}
                    >
                      <span className="text-xs text-muted-foreground">Partial: </span>
                      <span className={`text-sm font-bold ${getScoreColor(match.partialScore)}`}>
                        {match.partialScore}%
                      </span>
                    </div>
                    <div
                      className={`rounded-lg px-3 py-1.5 ${getScoreBg(match.score)}`}
                    >
                      <span className="text-xs text-muted-foreground">Ratio: </span>
                      <span className={`text-sm font-bold ${getScoreColor(match.score)}`}>
                        {match.score}%
                      </span>
                    </div>
                  </div>
                </div>
              ))}
            </div>
          )}
        </div>
      )}

      {/* Algorithm explanation */}
      <div className="rounded-xl border bg-card p-6 space-y-3">
        <h3 className="font-semibold">Algoritmos de FuzzySharp</h3>
        <div className="grid grid-cols-2 gap-4 text-sm">
          <div>
            <p className="font-medium text-primary">TokenSetRatio</p>
            <p className="text-muted-foreground">
              Ignora palabras duplicadas y orden. Mejor para preguntas con diferente redacción.
            </p>
          </div>
          <div>
            <p className="font-medium text-primary">TokenSortRatio</p>
            <p className="text-muted-foreground">
              Ordena palabras alfabéticamente antes de comparar. Bueno para mismo contenido, diferente orden.
            </p>
          </div>
          <div>
            <p className="font-medium text-primary">PartialRatio</p>
            <p className="text-muted-foreground">
              Busca la mejor subcadena coincidente. Útil cuando una pregunta contiene a otra.
            </p>
          </div>
          <div>
            <p className="font-medium text-primary">Ratio</p>
            <p className="text-muted-foreground">
              Comparación directa caracter por caracter (Levenshtein). Más estricto.
            </p>
          </div>
        </div>
      </div>

      {/* Keyword Selector Popup */}
      <KeywordSelectorPopup
        open={keywordPopupOpen}
        onClose={() => setKeywordPopupOpen(false)}
        questionText={inputText}
        onSearch={handleKeywordSearch}
        searching={searchingWithKeywords}
      />
    </div>
  );
}
