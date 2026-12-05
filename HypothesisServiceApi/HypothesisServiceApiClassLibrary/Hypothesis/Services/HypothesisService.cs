using System.Net.Http.Json;
using BranchstormDomain.Domain;
using BranchstormDomain.Security;
using BranchstormDomain.Util;
using HypothesisServiceApi.Hypothesis.Entities.Dtos;
using HypothesisServiceApi.Hypothesis.Entities.Results;
using HypothesisServiceApi.Hypothesis.Repositories;

namespace HypothesisServiceApi.Hypothesis.Services
{
    public class HypothesisService(
        IHypothesisRepository hypothesisRepository,
        HttpClient httpClient,
        ILinkAccessClient linkAccess
    ) : IHypothesisService
    {
        private readonly IHypothesisRepository hypothesisRepository = hypothesisRepository;
        private readonly HttpClient httpClient = httpClient;

        public async Task<HypothesisResult> CreateAsync(HypothesisDto hypothesisDto)
        {
            hypothesisDto.ValidateDomain();

            // Só quem escreve na árvore do nó cria hipótese nele (avaliador não).
            await EnsureCanWriteLinkAsync(hypothesisDto.LinkCode);

            hypothesisDto.Code = DeterministicGuid.Generate(hypothesisDto).ToString();

            return await hypothesisRepository.CreateAsync(hypothesisDto);
        }

        public async Task<HypothesisResult?> FindOneAsync(string code)
        {
            if (string.IsNullOrWhiteSpace(code))
            {
                throw new ArgumentException("Code cannot be null or empty.", nameof(code));
            }

            HypothesisResult? hypothesis = await hypothesisRepository.FindOneAsync(code);

            // Hipótese de um nó que o usuário não pode ler: 404, como se não existisse.
            if (hypothesis is null || await linkAccess.GetAsync(hypothesis.LinkCode) is null)
            {
                return null;
            }

            return hypothesis;
        }

        public async Task<IEnumerable<HypothesisResult>> FindByLinkCodeAsync(string linkCode)
        {
            if (string.IsNullOrWhiteSpace(linkCode))
            {
                throw new ArgumentException("LinkCode cannot be null or empty.", nameof(linkCode));
            }

            if (await linkAccess.GetAsync(linkCode) is null)
            {
                throw new ResourceNotFoundException("Nó não encontrado.");
            }

            return await hypothesisRepository.FindByLinkCodeAsync(linkCode);
        }

        public async Task<IEnumerable<HypothesisResult>> FindByLinkCodesAsync(IEnumerable<string> linkCodes)
        {
            if (linkCodes == null || !linkCodes.Any())
            {
                throw new ArgumentException("LinkCodes cannot be null or empty.", nameof(linkCodes));
            }

            var codes = linkCodes.ToList();
            if (codes.Count > 100)
            {
                throw new ArgumentException("Maximum 100 link codes allowed at once.", nameof(linkCodes));
            }

            // Só os nós que o usuário pode ler; os outros somem da resposta.
            HashSet<string> readable = (await linkAccess.GetManyAsync(codes)).Select(a => a.Code).ToHashSet();
            if (readable.Count == 0)
            {
                return [];
            }

            return await hypothesisRepository.FindByLinkCodesAsync(codes.Where(readable.Contains).ToList());
        }

        public async Task<HypothesisResult> RegisterResultAsync(string code, string result)
        {
            if (string.IsNullOrWhiteSpace(code))
            {
                throw new ArgumentException("Code cannot be null or empty.", nameof(code));
            }

            if (string.IsNullOrWhiteSpace(result))
            {
                throw new ArgumentException("Result cannot be null or empty.", nameof(result));
            }

            if (result.Length > 50)
            {
                throw new ArgumentException("Result must have at most 50 characters.", nameof(result));
            }

            HypothesisResult current = await hypothesisRepository.FindOneAsync(code)
                ?? throw new ResourceNotFoundException("Hipótese não encontrada.");

            await EnsureCanWriteLinkAsync(current.LinkCode);

            var hypothesis = await hypothesisRepository.RegisterResultAsync(code, result);

            await UpdateLinkValidationAsync(hypothesis.LinkCode, result);

            return hypothesis;
        }

        private async Task EnsureCanWriteLinkAsync(string linkCode)
        {
            LinkAccess access = await linkAccess.GetAsync(linkCode)
                ?? throw new ResourceNotFoundException("Nó não encontrado.");

            if (!access.CanWrite)
            {
                throw new ForbiddenAccessException("Avaliadores só podem ler e comentar.");
            }
        }

        private async Task UpdateLinkValidationAsync(string linkCode, string result)
        {
            try
            {
                var validationDto = new { Validation = result };
                await httpClient.PutAsJsonAsync($"api/idea/validation/{linkCode}", validationDto);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error updating link validation: {ex.Message}");
            }
        }
    }
}
