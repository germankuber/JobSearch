import { useState, useEffect, useCallback } from "react";
import { motion, AnimatePresence } from "framer-motion";
import {
  ChevronLeft,
  ChevronRight,
  Check,
  SkipForward,
  Loader2,
  X,
  Keyboard,
  Search,
} from "lucide-react";
import { Button, RadioGroup, SimpleSelect, Switch } from "@/shared/ui";
import {
  apiClient,
  ConfigurationFormQuestionDto,
  FormQuestionScope,
  FormQuestionStatus,
  AnswerFormQuestionRequest,
  SearchByKeywordsCommand,
  SimilarQuestionByKeywordsDto,
} from "@/shared/api";
import { AnswerToolbar } from "./AnswerToolbar";
import { AppliedJobsPopup } from "./AppliedJobsPopup";
import { KeywordSelectorPopup } from "./KeywordSelectorPopup";
import { SimilarQuestionsPopup } from "./SimilarQuestionsPopup";

interface CardModeQuestionsProps {
  questions: ConfigurationFormQuestionDto[];
  configurationId: string;
  currentPage: number;
  totalPages: number;
  onComplete: () => void;
  onExit: () => void;
}

const scopeOptions = [
  {
    value: FormQuestionScope.Provider,
    label: "Global",
    description: "Aplica a todos los trabajos",
  },
  {
    value: FormQuestionScope.Configuration,
    label: "Esta config",
    description: "Solo esta busqueda",
  },
];

export function CardModeQuestions({
  questions,
  configurationId,
  currentPage,
  totalPages,
  onComplete,
  onExit,
}: CardModeQuestionsProps) {
  const [currentIndex, setCurrentIndex] = useState(0);
  const [answer, setAnswer] = useState("");
  const [scope, setScope] = useState<FormQuestionScope>(FormQuestionScope.Provider);
  const [saving, setSaving] = useState(false);
  const [direction, setDirection] = useState(0);
  const [answeredCount, setAnsweredCount] = useState(0);
  const [skippedCount, setSkippedCount] = useState(0);

  // Search similar questions checkbox
  const [searchSimilar, setSearchSimilar] = useState(true);

  // Keyword selector popup state
  const [keywordPopupOpen, setKeywordPopupOpen] = useState(false);
  const [searchingKeywords, setSearchingKeywords] = useState(false);

  // Similar questions popup state
  const [similarPopupOpen, setSimilarPopupOpen] = useState(false);
  const [similarResults, setSimilarResults] = useState<SimilarQuestionByKeywordsDto[]>([]);
  const [savedAnswer, setSavedAnswer] = useState<string>("");

  // Checkbox multi-select state
  const [selectedOptions, setSelectedOptions] = useState<Set<string>>(new Set());

  const currentQuestion = questions[currentIndex];
  const isLastQuestion = currentIndex === questions.length - 1;
  const isLastPage = currentPage >= totalPages;
  const isReallyLast = isLastQuestion && isLastPage;
  const progress = ((currentIndex + 1) / questions.length) * 100;
  const isCheckbox = currentQuestion?.fieldType === "Checkbox";

  // Initialize answer from current question
  useEffect(() => {
    if (currentQuestion) {
      const existingAnswer = currentQuestion.answer || "";
      setAnswer(existingAnswer);
      setScope(FormQuestionScope.Provider);

      // For checkbox, parse JSON array if exists
      if (currentQuestion.fieldType === "Checkbox" && existingAnswer) {
        try {
          const parsed = JSON.parse(existingAnswer);
          if (Array.isArray(parsed)) {
            setSelectedOptions(new Set(parsed));
          } else {
            setSelectedOptions(new Set());
          }
        } catch {
          setSelectedOptions(new Set());
        }
      } else {
        setSelectedOptions(new Set());
      }
    }
  }, [currentQuestion]);

  const goToNext = useCallback(() => {
    if (isLastQuestion) {
      onComplete();
    } else {
      setDirection(1);
      setCurrentIndex((prev) => prev + 1);
    }
  }, [isLastQuestion, onComplete]);

  const goToPrevious = useCallback(() => {
    if (currentIndex > 0) {
      setDirection(-1);
      setCurrentIndex((prev) => prev - 1);
    }
  }, [currentIndex]);

  const toggleCheckboxOption = (option: string) => {
    setSelectedOptions((prev) => {
      const next = new Set(prev);
      if (next.has(option)) {
        next.delete(option);
      } else {
        next.add(option);
      }
      return next;
    });
  };

  const saveAndNext = async () => {
    // For checkbox, check if any option is selected
    const finalAnswer = isCheckbox
      ? JSON.stringify(Array.from(selectedOptions))
      : answer.trim();

    if (!currentQuestion?.id || (isCheckbox ? selectedOptions.size === 0 : !answer.trim())) return;

    setSaving(true);
    try {
      const request = new AnswerFormQuestionRequest({
        answer: finalAnswer,
        scope,
        providerId: scope === FormQuestionScope.Provider ? "11111111-1111-1111-1111-111111111111" : undefined,
        configurationId: scope === FormQuestionScope.Configuration ? configurationId : undefined,
      });

      await apiClient.answerFormQuestion(currentQuestion.id, request);
      setAnsweredCount((prev) => prev + 1);
      setSavedAnswer(finalAnswer);

      // If search similar is checked, show keyword selector
      if (searchSimilar) {
        setKeywordPopupOpen(true);
      } else {
        goToNext();
      }
    } catch (err) {
      console.error("Error saving answer:", err);
      goToNext();
    } finally {
      setSaving(false);
    }
  };

  const handleKeywordSearch = async (keywords: string[]) => {
    setSearchingKeywords(true);
    try {
      const command = new SearchByKeywordsCommand({
        keywords,
        excludeQuestionId: currentQuestion?.id,
        threshold: 70,
      });
      const response = await apiClient.searchByKeywords(command);

      if (response.similarQuestions && response.similarQuestions.length > 0) {
        setSimilarResults(response.similarQuestions);
        setKeywordPopupOpen(false);
        setSimilarPopupOpen(true);
      } else {
        // No results, close and continue
        setKeywordPopupOpen(false);
        goToNext();
      }
    } catch (err) {
      console.error("Error searching by keywords:", err);
      setKeywordPopupOpen(false);
      goToNext();
    } finally {
      setSearchingKeywords(false);
    }
  };

  const handleKeywordPopupClose = () => {
    setKeywordPopupOpen(false);
    goToNext();
  };

  const handleSimilarPopupClose = () => {
    setSimilarPopupOpen(false);
    setSimilarResults([]);
    goToNext();
  };

  const handleSimilarApplied = (count: number) => {
    setAnsweredCount((prev) => prev + count);
  };

  const skipQuestion = () => {
    setSkippedCount((prev) => prev + 1);
    goToNext();
  };

  // Keyboard shortcuts
  useEffect(() => {
    const handleKeyDown = (e: KeyboardEvent) => {
      if (e.key === "Enter" && !e.shiftKey && answer.trim()) {
        e.preventDefault();
        saveAndNext();
      } else if (e.key === "ArrowLeft") {
        e.preventDefault();
        goToPrevious();
      } else if (e.key === "ArrowRight" && !answer.trim()) {
        e.preventDefault();
        skipQuestion();
      }
    };

    window.addEventListener("keydown", handleKeyDown);
    return () => window.removeEventListener("keydown", handleKeyDown);
  }, [answer, goToPrevious, goToNext]);

  const cardVariants = {
    enter: (direction: number) => ({
      x: direction > 0 ? 300 : -300,
      opacity: 0,
      scale: 0.9,
    }),
    center: {
      x: 0,
      opacity: 1,
      scale: 1,
    },
    exit: (direction: number) => ({
      x: direction < 0 ? 300 : -300,
      opacity: 0,
      scale: 0.9,
    }),
  };

  const getFieldTypeLabel = (fieldType: string | undefined) => {
    switch (fieldType) {
      case "Text":
        return "Texto";
      case "TextArea":
        return "Texto largo";
      case "Select":
        return "Seleccion";
      case "Radio":
        return "Opcion unica";
      case "Checkbox":
        return "Opcion multiple";
      case "Autocomplete":
        return "Autocompletar";
      default:
        return fieldType;
    }
  };

  if (!currentQuestion) {
    return (
      <div className="flex items-center justify-center h-96">
        <Loader2 className="h-8 w-8 animate-spin" />
      </div>
    );
  }

  return (
    <div className="flex flex-col items-center gap-6 max-w-5xl mx-auto px-4 w-full">
      {/* Header with progress */}
      <div className="w-full flex items-center justify-between">
        <Button variant="ghost" size="sm" onClick={onExit}>
          <X className="h-4 w-4 mr-2" />
          Salir
        </Button>
        <div className="flex items-center gap-4">
          <span className="text-sm text-muted-foreground">
            {currentIndex + 1} / {questions.length}
            {totalPages > 1 && (
              <span className="ml-2 text-primary">
                (Pag. {currentPage}/{totalPages})
              </span>
            )}
          </span>
          <div className="flex items-center gap-2 text-xs text-muted-foreground">
            <span className="text-green-500">{answeredCount} respondidas</span>
            <span className="text-yellow-500">{skippedCount} omitidas</span>
          </div>
        </div>
      </div>

      {/* Progress bar */}
      <div className="w-full h-2 bg-muted rounded-full overflow-hidden">
        <motion.div
          className="h-full bg-primary"
          initial={{ width: 0 }}
          animate={{ width: `${progress}%` }}
          transition={{ duration: 0.3 }}
        />
      </div>

      {/* Card */}
      <AnimatePresence mode="wait" custom={direction}>
        <motion.div
          key={currentQuestion.id}
          custom={direction}
          variants={cardVariants}
          initial="enter"
          animate="center"
          exit="exit"
          transition={{
            x: { type: "spring", stiffness: 300, damping: 30 },
            opacity: { duration: 0.2 },
          }}
          className="w-full"
        >
          <div className="rounded-2xl border-2 border-primary/20 bg-card p-8 shadow-xl">
            {/* Question header */}
            <div className="flex items-center gap-3 mb-4">
              <span className="inline-flex items-center rounded-full bg-primary/10 px-3 py-1 text-sm font-medium text-primary">
                {getFieldTypeLabel(currentQuestion.fieldType)}
              </span>
              {(currentQuestion as { isRequired?: boolean }).isRequired !== false ? (
                <span className="inline-flex items-center rounded-full bg-red-500/10 px-2 py-0.5 text-xs font-medium text-red-500">
                  Requerido
                </span>
              ) : (
                <span className="inline-flex items-center rounded-full bg-gray-500/10 px-2 py-0.5 text-xs font-medium text-gray-500">
                  Opcional
                </span>
              )}
              {currentQuestion.status === FormQuestionStatus.Answered && (
                <span className="inline-flex items-center rounded-full bg-green-500/10 px-2 py-0.5 text-xs font-medium text-green-500">
                  Ya respondida
                </span>
              )}
            </div>

            {/* Question text */}
            <h2 className="text-xl font-semibold mb-4 text-foreground leading-relaxed">
              {currentQuestion.questionText}
            </h2>

            {/* Applied Jobs */}
            <AppliedJobsPopup
              appliedJobs={(currentQuestion as { appliedJobs?: { id: string; jobTitle?: string; company?: string }[] }).appliedJobs || []}
              maxVisible={3}
            />

            {/* Answer input */}
            <div className="space-y-4">
              {isCheckbox && currentQuestion.options && currentQuestion.options.length > 0 ? (
                // Checkbox multi-select
                <div className="space-y-2">
                  <p className="text-sm text-muted-foreground mb-2">
                    Selecciona todas las opciones que apliquen:
                  </p>
                  <div className="grid gap-2">
                    {currentQuestion.options.map((option) => (
                      <div
                        key={option}
                        className={`
                          flex items-center gap-3 p-3 rounded-lg border cursor-pointer transition-all
                          ${selectedOptions.has(option)
                            ? "border-primary bg-primary/10"
                            : "border-border bg-card hover:border-primary/50"
                          }
                        `}
                        onClick={() => toggleCheckboxOption(option)}
                      >
                        <div onClick={(e) => e.stopPropagation()}>
                          <Switch
                            checked={selectedOptions.has(option)}
                            onChange={() => toggleCheckboxOption(option)}
                          />
                        </div>
                        <span className="text-foreground">{option}</span>
                      </div>
                    ))}
                  </div>
                  {selectedOptions.size > 0 && (
                    <p className="text-sm text-primary mt-2">
                      {selectedOptions.size} opcion{selectedOptions.size !== 1 ? "es" : ""} seleccionada{selectedOptions.size !== 1 ? "s" : ""}
                    </p>
                  )}
                </div>
              ) : currentQuestion.options && currentQuestion.options.length > 0 ? (
                // Single select (Radio/Select)
                <SimpleSelect
                  options={currentQuestion.options.map((opt) => ({
                    value: opt,
                    label: opt,
                  }))}
                  value={answer}
                  onChange={setAnswer}
                  placeholder="Seleccionar respuesta..."
                />
              ) : (
                // Text input
                <div className="space-y-3">
                  <textarea
                    rows={3}
                    value={answer}
                    onChange={(e) => setAnswer(e.target.value)}
                    className="w-full rounded-xl border-2 border-border bg-input px-4 py-3 text-lg text-foreground placeholder:text-muted-foreground focus:border-primary focus:outline-none focus:ring-2 focus:ring-primary/30 transition-all resize-none"
                    placeholder="Escribe tu respuesta..."
                    autoFocus
                  />
                  <AnswerToolbar
                    answerText={answer}
                    questionId={currentQuestion.id || ""}
                    onAnswerChange={setAnswer}
                    disabled={saving}
                  />
                </div>
              )}

              {/* Scope selector */}
              <div>
                <label className="text-sm font-medium text-muted-foreground mb-2 block">
                  Alcance de la respuesta
                </label>
                <RadioGroup
                  options={scopeOptions}
                  value={scope}
                  onChange={setScope}
                  direction="horizontal"
                  size="sm"
                />
              </div>

              {/* Search similar toggle */}
              <div className="flex items-center gap-2">
                <Switch
                  checked={searchSimilar}
                  onChange={setSearchSimilar}
                />
                <Search className="h-4 w-4 text-muted-foreground" />
                <span className="text-sm text-muted-foreground">
                  Buscar preguntas similares al guardar
                </span>
              </div>
            </div>
          </div>
        </motion.div>
      </AnimatePresence>

      {/* Navigation buttons */}
      <div className="flex items-center justify-center gap-4 w-full">
        <Button
          variant="outline"
          size="lg"
          onClick={goToPrevious}
          disabled={currentIndex === 0}
          className="w-32"
        >
          <ChevronLeft className="h-5 w-5 mr-1" />
          Anterior
        </Button>

        <Button
          variant="outline"
          size="lg"
          onClick={skipQuestion}
          className="w-32"
        >
          <SkipForward className="h-5 w-5 mr-1" />
          Omitir
        </Button>

        <Button
          size="lg"
          onClick={saveAndNext}
          disabled={saving || (isCheckbox ? selectedOptions.size === 0 : !answer.trim())}
          className="w-48"
        >
          {saving ? (
            <Loader2 className="h-5 w-5 animate-spin mr-2" />
          ) : (
            <Check className="h-5 w-5 mr-2" />
          )}
          {isReallyLast ? "Finalizar" : isLastQuestion ? "Sig. Pagina" : "Guardar"}
          {!isReallyLast && <ChevronRight className="h-5 w-5 ml-1" />}
        </Button>
      </div>

      {/* Keyboard shortcuts */}
      <div className="flex items-center gap-6 text-xs text-muted-foreground">
        <div className="flex items-center gap-1">
          <Keyboard className="h-3 w-3" />
          <span>Atajos:</span>
        </div>
        <div className="flex items-center gap-1">
          <kbd className="px-1.5 py-0.5 bg-muted rounded text-[10px] font-mono">Enter</kbd>
          <span>Guardar</span>
        </div>
        <div className="flex items-center gap-1">
          <kbd className="px-1.5 py-0.5 bg-muted rounded text-[10px] font-mono">←</kbd>
          <kbd className="px-1.5 py-0.5 bg-muted rounded text-[10px] font-mono">→</kbd>
          <span>Navegar</span>
        </div>
      </div>

      {/* Keyword Selector Popup */}
      <KeywordSelectorPopup
        open={keywordPopupOpen}
        onClose={handleKeywordPopupClose}
        questionText={currentQuestion.questionText || ""}
        onSearch={handleKeywordSearch}
        searching={searchingKeywords}
      />

      {/* Similar Questions Popup */}
      <SimilarQuestionsPopup
        open={similarPopupOpen}
        onClose={handleSimilarPopupClose}
        similarQuestions={similarResults}
        answer={savedAnswer}
        scope={scope}
        configurationId={configurationId}
        onApplied={handleSimilarApplied}
      />
    </div>
  );
}
