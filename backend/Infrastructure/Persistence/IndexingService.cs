using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using ChatBotApi.Application.Common.Interfaces;
using ChatBotApi.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace ChatBotApi.Infrastructure.Persistence;

public class IndexingService : IIndexingService
{
    private readonly ChatDbContext _context;
    private readonly IEmbeddingService _embeddingService;
    private readonly IQdrantService _qdrantService;
    private readonly IConfiguration _configuration;
    private readonly ILogger<IndexingService> _logger;

    public IndexingService(
        ChatDbContext context,
        IEmbeddingService embeddingService,
        IQdrantService qdrantService,
        IConfiguration configuration,
        ILogger<IndexingService> logger)
    {
        _context = context;
        _embeddingService = embeddingService;
        _qdrantService = qdrantService;
        _configuration = configuration;
        _logger = logger;
    }

    private int ChunkSize => int.TryParse(_configuration["RAG:ChunkSize"], out var size) ? size : 800;
    private int ChunkOverlap => int.TryParse(_configuration["RAG:ChunkOverlap"], out var overlap) ? overlap : 150;

    public async Task<int> IndexAllAsync()
    {
        var stopwatch = Stopwatch.StartNew();
        _logger.LogInformation("Starting travel database indexing pipeline...");

        var rawDocuments = new List<RawDocument>();

        // 1. Fetch Hotels
        _logger.LogInformation("Reading Hotels from SQL Server...");
        var hotels = await _context.Hotels.AsNoTracking().ToListAsync();
        foreach (var hotel in hotels)
        {
            var text = $"Hotel Name: {hotel.Name}. Address: {hotel.Address}. Rating: {hotel.Rating}. Description: {hotel.Description} Location: {hotel.City}, {hotel.Country}.";
            rawDocuments.Add(new RawDocument(hotel.Id.ToString(), "Hotel", text, hotel.City, hotel.Country));
        }

        // 2. Fetch Restaurants
        _logger.LogInformation("Reading Restaurants from SQL Server...");
        var restaurants = await _context.Restaurants.AsNoTracking().ToListAsync();
        foreach (var rest in restaurants)
        {
            var text = $"Restaurant Name: {rest.Name}. Cuisine: {rest.CuisineType}. Address: {rest.Address}. Rating: {rest.Rating}. Description: {rest.Description} Location: {rest.City}, {rest.Country}.";
            rawDocuments.Add(new RawDocument(rest.Id.ToString(), "Restaurant", text, rest.City, rest.Country));
        }

        // 3. Fetch Attractions
        _logger.LogInformation("Reading Attractions from SQL Server...");
        var attractions = await _context.Attractions.AsNoTracking().ToListAsync();
        foreach (var attr in attractions)
        {
            var text = $"Attraction Name: {attr.Name}. Location: {attr.Location}. Entry Fee: {attr.EntryFee} EGP. Description: {attr.Description} City: {attr.City}, Country: {attr.Country}.";
            rawDocuments.Add(new RawDocument(attr.Id.ToString(), "Attraction", text, attr.City, attr.Country));
        }

        // 4. Fetch Visa Information
        _logger.LogInformation("Reading Visa Information from SQL Server...");
        var visas = await _context.VisaInfos.AsNoTracking().ToListAsync();
        foreach (var visa in visas)
        {
            var text = $"Visa Information: {visa.Country}. Requirements: {visa.Requirements} Processing Time: {visa.ProcessingTime}. Fee: {visa.Fee} USD.";
            rawDocuments.Add(new RawDocument(visa.Id.ToString(), "VisaInfo", text, string.Empty, "Egypt"));
        }

        // 5. Fetch Cities
        _logger.LogInformation("Reading Cities from SQL Server...");
        var cities = await _context.Cities.AsNoTracking().ToListAsync();
        foreach (var city in cities)
        {
            var text = $"City Name: {city.Name}. Country: {city.Country}. Description: {city.Description}";
            rawDocuments.Add(new RawDocument(city.Id.ToString(), "City", text, city.Name, city.Country));
        }

        // 6. Fetch Destinations
        _logger.LogInformation("Reading Destinations from SQL Server...");
        var destinations = await _context.Destinations.AsNoTracking().ToListAsync();
        foreach (var dest in destinations)
        {
            var text = $"Destination Name: {dest.Name}. Country: {dest.Country}. Best Time to Visit: {dest.BestTimeToVisit}. Description: {dest.Description}";
            rawDocuments.Add(new RawDocument(dest.Id.ToString(), "Destination", text, string.Empty, dest.Country));
        }

        if (rawDocuments.Count == 0)
        {
            _logger.LogWarning("No travel records found in database to index.");
            return 0;
        }

        _logger.LogInformation("Loaded {Count} travel records from database. Chunking...", rawDocuments.Count);

        // Chunking step
        var chunks = new List<DocumentChunk>();
        foreach (var doc in rawDocuments)
        {
            chunks.AddRange(ChunkText(doc));
        }

        _logger.LogInformation("Created {ChunkCount} chunks from {DocCount} records. Ensuring vector collection exists...", chunks.Count, rawDocuments.Count);
        
        // Ensure Qdrant collection exists
        await _qdrantService.CreateCollectionAsync();

        // Generate embeddings in batches of 20
        _logger.LogInformation("Generating embeddings for {Count} chunks...", chunks.Count);
        const int batchSize = 20;
        for (int i = 0; i < chunks.Count; i += batchSize)
        {
            int currentBatchSize = Math.Min(batchSize, chunks.Count - i);
            var batch = chunks.GetRange(i, currentBatchSize);
            
            var textsToEmbed = new List<string>();
            foreach (var chunk in batch)
            {
                textsToEmbed.Add(chunk.Content);
            }

            try
            {
                var embeddings = await _embeddingService.GenerateEmbeddingsAsync(textsToEmbed);
                for (int j = 0; j < batch.Count; j++)
                {
                    batch[j].Embedding = embeddings[j];
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to generate embeddings for batch starting at {Index}.", i);
                throw;
            }
        }

        // Save chunks in Qdrant
        _logger.LogInformation("Upserting vectors into Qdrant...");
        await _qdrantService.SaveChunksAsync(chunks);

        stopwatch.Stop();
        _logger.LogInformation("Indexing pipeline completed. Processed {DocCount} records, saved {ChunkCount} vector chunks in {Time}ms.", 
            rawDocuments.Count, chunks.Count, stopwatch.ElapsedMilliseconds);

        return chunks.Count;
    }

    public async Task<int> ReindexAllAsync()
    {
        _logger.LogInformation("Reindexing triggered. Deleting existing Qdrant collection...");
        await _qdrantService.DeleteCollectionAsync();
        return await IndexAllAsync();
    }

    private List<DocumentChunk> ChunkText(RawDocument doc)
    {
        var chunks = new List<DocumentChunk>();
        var text = doc.Content;
        var limit = ChunkSize;
        var overlap = ChunkOverlap;

        if (string.IsNullOrWhiteSpace(text))
            return chunks;

        if (text.Length <= limit)
        {
            chunks.Add(new DocumentChunk
            {
                Id = Guid.NewGuid().ToString(),
                EntityId = doc.EntityId,
                EntityType = doc.EntityType,
                Content = text,
                Source = "SQL Server",
                City = doc.City,
                Country = doc.Country,
                CreatedDate = DateTime.UtcNow
            });
            return chunks;
        }

        int start = 0;
        while (start < text.Length)
        {
            int end = Math.Min(start + limit, text.Length);

            // Align to word boundary
            if (end < text.Length)
            {
                int lastSpace = text.LastIndexOf(' ', end, end - start);
                if (lastSpace > start + (limit / 2))
                {
                    end = lastSpace;
                }
            }

            var chunkText = text.Substring(start, end - start).Trim();
            if (!string.IsNullOrEmpty(chunkText))
            {
                chunks.Add(new DocumentChunk
                {
                    Id = Guid.NewGuid().ToString(),
                    EntityId = doc.EntityId,
                    EntityType = doc.EntityType,
                    Content = chunkText,
                    Source = "SQL Server",
                    City = doc.City,
                    Country = doc.Country,
                    CreatedDate = DateTime.UtcNow
                });
            }

            int step = end - start;
            start += step - overlap;

            if (step <= overlap || overlap >= limit)
            {
                start = end;
            }
            if (start >= text.Length || end >= text.Length)
            {
                break;
            }
        }

        return chunks;
    }

    private record RawDocument(string EntityId, string EntityType, string Content, string City, string Country);
}
