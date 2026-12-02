import { Link } from "react-router-dom";
import { PlusCircleIcon } from "lucide-react";
import { CampaignApiStatusList } from "../components/CampaignApiStatusList";
import { Pagination } from "../components/Pagination";
import { SearchFilters } from "../components/SearchFilters";
import { useSearchFilters } from "../lib/useSearchFilters";
import { useCampaigns, useDebounced } from "../lib/useCampaigns";

export default function CampaignsPage() {
  // os filtros ficam na URL: /campaigns?category=Roupas&keyword=casaco
  const { category, keyword, page, setParam, setPage } = useSearchFilters();

  // get the campaigns from the API
  const debouncedKeywordFilter = useDebounced(keyword, 300);
  const { campaigns, totalCount, totalPages, loading, error, reload } = useCampaigns(
    category,
    debouncedKeywordFilter,
    page,
  );

  return (
    <div className="mx-auto max-w-6xl space-y-6">
      <header>
        <h1 className="text-3xl font-extrabold text-dark">Campanhas</h1>
        <p className="mt-1 text-neutral-600">
          Encontre uma causa e ajude com o que você tem em casa.
        </p>
      </header>

      <SearchFilters label="Buscar campanhas" category={category} keyword={keyword} setParam={setParam} />

      <div className="flex justify-between w-full">
        {/* result */}
        <p aria-live="polite" className="text-sm text-neutral-600">
          {loading
            ? "Buscando..."
            : error
              ? ""
              : `${totalCount} ${totalCount === 1 ? "campanha encontrada" : "campanhas encontradas"}`}
        </p>

        <Link to="/create-campaign">
          <button className="flex h-14 w-50 items-center justify-center gap-2 rounded-2xl bg-primary text-white cursor-pointer">
            <PlusCircleIcon className="w-5 h-5"/>
            <span>Nova campanha</span>
          </button>
        </Link>
      </div>

      <CampaignApiStatusList
        campaigns={campaigns}
        loading={loading}
        error={error}
        onRetry={reload}
        emptyMessage="Nenhuma campanha encontrada. Tente outra palavra ou categoria."
      />

      {!error && <Pagination page={page} totalPages={totalPages} onChange={setPage} />}
    </div>
  );
}
