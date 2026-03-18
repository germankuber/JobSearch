import { useState } from "react";
import { Plus, X, Brain, Sparkles } from "lucide-react";
import { Button, Switch, Slider } from "@/shared/ui";

export interface SearchFilterData {
  includeKeywords: string[];
  excludeKeywords: string[];
  aiFilteringEnabled: boolean;
  aiFilteringInstructions: string;
  aiFilteringThreshold: number;
}

interface SearchFilterFormProps {
  value: SearchFilterData;
  onChange: (value: SearchFilterData) => void;
}

export function SearchFilterForm({ value, onChange }: SearchFilterFormProps) {
  const [newIncludeKeyword, setNewIncludeKeyword] = useState("");
  const [newExcludeKeyword, setNewExcludeKeyword] = useState("");

  const handleAddIncludeKeyword = () => {
    const keyword = newIncludeKeyword.trim();
    if (keyword && !value.includeKeywords.includes(keyword)) {
      onChange({
        ...value,
        includeKeywords: [...value.includeKeywords, keyword],
      });
      setNewIncludeKeyword("");
    }
  };

  const handleRemoveIncludeKeyword = (keyword: string) => {
    onChange({
      ...value,
      includeKeywords: value.includeKeywords.filter((k) => k !== keyword),
    });
  };

  const handleAddExcludeKeyword = () => {
    const keyword = newExcludeKeyword.trim();
    if (keyword && !value.excludeKeywords.includes(keyword)) {
      onChange({
        ...value,
        excludeKeywords: [...value.excludeKeywords, keyword],
      });
      setNewExcludeKeyword("");
    }
  };

  const handleRemoveExcludeKeyword = (keyword: string) => {
    onChange({
      ...value,
      excludeKeywords: value.excludeKeywords.filter((k) => k !== keyword),
    });
  };

  return (
    <div className="space-y-6">
      {/* Keywords Section */}
      <div className="rounded-xl border bg-card p-6">
        <h3 className="mb-4 text-lg font-semibold flex items-center gap-2">
          <Sparkles className="h-5 w-5 text-yellow-500" />
          Filtros por Palabras Clave
        </h3>

        <div className="grid gap-6 md:grid-cols-2">
          {/* Include Keywords */}
          <div className="space-y-3">
            <label className="text-sm font-medium text-green-500">
              Incluir (debe contener alguna)
            </label>
            <p className="text-xs text-muted-foreground">
              Solo se procesaran ofertas que contengan al menos una de estas palabras
            </p>
            <div className="flex gap-2">
              <input
                type="text"
                value={newIncludeKeyword}
                onChange={(e) => setNewIncludeKeyword(e.target.value)}
                onKeyDown={(e) => e.key === "Enter" && (e.preventDefault(), handleAddIncludeKeyword())}
                className="flex-1 rounded-lg border bg-background px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-ring"
                placeholder="Ej: React, TypeScript, Senior"
              />
              <Button
                type="button"
                variant="outline"
                size="icon"
                onClick={handleAddIncludeKeyword}
              >
                <Plus className="h-4 w-4" />
              </Button>
            </div>
            <div className="flex flex-wrap gap-2">
              {value.includeKeywords.map((keyword) => (
                <span
                  key={keyword}
                  className="inline-flex items-center gap-1 rounded-full bg-green-500/10 px-3 py-1 text-sm text-green-500"
                >
                  {keyword}
                  <button
                    type="button"
                    onClick={() => handleRemoveIncludeKeyword(keyword)}
                    className="hover:text-green-700"
                  >
                    <X className="h-3 w-3" />
                  </button>
                </span>
              ))}
              {value.includeKeywords.length === 0 && (
                <span className="text-xs text-muted-foreground italic">
                  Sin filtro (todas las ofertas)
                </span>
              )}
            </div>
          </div>

          {/* Exclude Keywords */}
          <div className="space-y-3">
            <label className="text-sm font-medium text-red-500">
              Excluir (no debe contener ninguna)
            </label>
            <p className="text-xs text-muted-foreground">
              Se omitiran ofertas que contengan cualquiera de estas palabras
            </p>
            <div className="flex gap-2">
              <input
                type="text"
                value={newExcludeKeyword}
                onChange={(e) => setNewExcludeKeyword(e.target.value)}
                onKeyDown={(e) => e.key === "Enter" && (e.preventDefault(), handleAddExcludeKeyword())}
                className="flex-1 rounded-lg border bg-background px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-ring"
                placeholder="Ej: Junior, Internship, Unpaid"
              />
              <Button
                type="button"
                variant="outline"
                size="icon"
                onClick={handleAddExcludeKeyword}
              >
                <Plus className="h-4 w-4" />
              </Button>
            </div>
            <div className="flex flex-wrap gap-2">
              {value.excludeKeywords.map((keyword) => (
                <span
                  key={keyword}
                  className="inline-flex items-center gap-1 rounded-full bg-red-500/10 px-3 py-1 text-sm text-red-500"
                >
                  {keyword}
                  <button
                    type="button"
                    onClick={() => handleRemoveExcludeKeyword(keyword)}
                    className="hover:text-red-700"
                  >
                    <X className="h-3 w-3" />
                  </button>
                </span>
              ))}
              {value.excludeKeywords.length === 0 && (
                <span className="text-xs text-muted-foreground italic">
                  Sin exclusiones
                </span>
              )}
            </div>
          </div>
        </div>
      </div>

      {/* AI Filtering Section */}
      <div className="rounded-xl border bg-card p-6">
        <div className="flex items-center justify-between mb-4">
          <h3 className="text-lg font-semibold flex items-center gap-2">
            <Brain className="h-5 w-5 text-purple-500" />
            Filtro por IA (Opcional)
          </h3>
          <Switch
            checked={value.aiFilteringEnabled}
            onChange={(checked) => onChange({ ...value, aiFilteringEnabled: checked })}
          />
        </div>

        {value.aiFilteringEnabled && (
          <div className="space-y-4">
            <div className="space-y-2">
              <Slider
                value={value.aiFilteringThreshold}
                onChange={(threshold) => onChange({ ...value, aiFilteringThreshold: threshold })}
                min={0}
                max={100}
                label={`Umbral de Relevancia: ${value.aiFilteringThreshold}%`}
              />
              <p className="text-xs text-muted-foreground">
                Solo se procesaran ofertas con un puntaje de relevancia igual o superior a este valor
              </p>
            </div>

            <div className="space-y-2">
              <label className="text-sm font-medium">
                Instrucciones para la IA
              </label>
              <textarea
                value={value.aiFilteringInstructions}
                onChange={(e) => onChange({ ...value, aiFilteringInstructions: e.target.value })}
                className="w-full rounded-lg border bg-background px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-ring min-h-[100px]"
                placeholder="Describe que tipo de ofertas te interesan. Ej: Busco posiciones de desarrollo frontend con React o Vue, preferiblemente en empresas de tecnologia. Me interesan roles senior o semi-senior con posibilidad de trabajo remoto."
              />
              <p className="text-xs text-muted-foreground">
                La IA evaluara cada oferta segun estas instrucciones y asignara un puntaje de relevancia
              </p>
            </div>
          </div>
        )}
      </div>
    </div>
  );
}
