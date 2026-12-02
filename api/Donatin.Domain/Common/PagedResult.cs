namespace Donatin.Domain.Common;

// uma página da busca + quantos itens existem no total (para o front montar a paginação)
public record PagedResult<T>(IReadOnlyList<T> Items, int TotalCount);
