namespace Donatin.Api.DTOs;

public record PagedResponseDTO<T>(IEnumerable<T> Items, int Page, int PageSize, int TotalCount)
{
  public const int DefaultPageSize = 30;
  public const int MaxPageSize = 50;
  public const int MaxPage = 100_000;

  public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
}
