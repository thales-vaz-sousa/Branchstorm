namespace IdeaApiClassLibrary.Link.Entities.Results
{
    /// <summary>Dono da árvore: autor da raiz e equipe da raiz.</summary>
    public record LinkOwnership
    {
        public string Code { get; init; } = string.Empty;
        public string? AutorCode { get; init; }
        public string? TeamCode { get; init; }
    }
}
