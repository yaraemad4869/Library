using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Library.Data;
using Library.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace Library.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class BooksController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IMemoryCache _cache;
        private readonly string _booksCacheKey = "BooksCache";
        private readonly string _bookIdCacheKey = "BookIdCache";
        private readonly ILogger<Book> _logger;
        public BooksController(AppDbContext context, IMemoryCache cache, ILogger<Book> logger)
        {
            _context = context;
            _cache = cache;
            _logger = logger;
        }

        // GET: api/Books
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Book>>> GetBooks()
        {
            try
            {
                if (_cache.TryGetValue(_booksCacheKey, out IEnumerable<Book> cachedBooks))
                {
                    _logger.LogInformation("Books retrieved from cache.");
                    return Ok(cachedBooks);
                }
                else
                {
                    var books = await 
                        _context.Books.ToListAsync();
                    if (books != null)
                    {
                        var cacheEntryOptions = new MemoryCacheEntryOptions()
                            .SetSlidingExpiration(TimeSpan.FromMinutes(5))
                            .SetAbsoluteExpiration(TimeSpan.FromHours(1));
                        _cache.Set(_booksCacheKey, books, cacheEntryOptions);
                        _logger.LogInformation("Books retrieved from database and cached.");

                        return Ok(books);
                    }
                    else
                    {
                        return NotFound("No Books Exist");
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting courses");
                return StatusCode(500, "Internal server error");
            }
        }

        // GET: api/Books/5
        [HttpGet("{id}")]
        public async Task<ActionResult<Book>> GetBook(int id)
        {
            try
            {
                if (_cache.TryGetValue(_bookIdCacheKey, out Book cachedBook))
                {
                    _logger.LogInformation($"Book with ID {id} retrieved from cache.");
                    return Ok(cachedBook);
                }
                else
                {
                    var book = await _context.Books.FindAsync(id);
                    if (book != null)
                    {
                        var cacheEntryOptions = new MemoryCacheEntryOptions()
                            .SetSlidingExpiration(TimeSpan.FromMinutes(5))
                            .SetAbsoluteExpiration(TimeSpan.FromHours(1));
                        _cache.Set(_bookIdCacheKey, book, cacheEntryOptions);
                        _logger.LogInformation($"Book with ID {id} retrieved from database and cached.");
                    }

                    if (book == null)
                    {
                        return NotFound("Book Doesn't Exist");
                    }

                    return book;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting courses");
                return StatusCode(500, "Internal server error");
            }
        }

        // PUT: api/Books/5
        [HttpPut("{id}")]
        public async Task<IActionResult> PutBook(int id, Book book)
        {
            if (id != book.Id)
            {
                _logger.LogWarning("Book ID mismatch in PUT request.");
                return BadRequest();
            }

            try
            {
                _context.Books.Update(book);
                await _context.SaveChangesAsync();
                _cache.Remove(_booksCacheKey);
                _cache.Remove(_bookIdCacheKey);
                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting courses");
                return StatusCode(500, "Internal server error");
            }
        }

        // POST: api/Books
        [HttpPost]
        public async Task<ActionResult<Book>> PostBook(Book book)
        {
            try
            {
                await _context.Books.AddAsync(book);
                await _context.SaveChangesAsync();
                _logger.LogInformation("New book added and saved to database.");
                _cache.Remove(_booksCacheKey);
                return CreatedAtAction("GetBook", new { id = book.Id }, book);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting courses");
                return StatusCode(500, "Internal server error");
            }
        }

        // DELETE: api/Books/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteBook(int id)
        {
            try
            {
                var book = await _context.Books.FindAsync(id);
                if (book == null)
                {
                    _logger.LogWarning($"Attempted to delete non-existent book with ID {id}.");
                    return NotFound("Book Doesn't Exist");
                }

                _context.Books.Remove(book);
                await _context.SaveChangesAsync();
                _cache.Remove(_booksCacheKey);
                _cache.Remove(_bookIdCacheKey);

                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting courses");
                return StatusCode(500, "Internal server error");
            }
        }
    }
}
