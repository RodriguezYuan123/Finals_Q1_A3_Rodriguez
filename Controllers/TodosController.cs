using Microsoft.AspNetCore.Mvc;
using TodoApi.Models;
using TodoApi.Services;

namespace TodoApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TodosController : ControllerBase
{
    // Thread-safe static in-memory store (no database required)
    private static readonly List<Todo> _todos = new();
    private static readonly object _lock = new();

    // ─────────────────────────────────────────────
    // GET /api/todos  →  200 OK
    // ─────────────────────────────────────────────
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<Todo>), StatusCodes.Status200OK)]
    public IActionResult Get()
    {
        lock (_lock) return Ok(_todos.ToList());
    }

    // ─────────────────────────────────────────────
    // GET /api/todos/verify  →  200 OK | 409 Conflict
    // Bonus Challenge B – Integrity Endpoint
    // ─────────────────────────────────────────────
    [HttpGet("verify")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public IActionResult Verify()
    {
        lock (_lock)
        {
            bool valid = BlockchainService.VerifyChain(_todos);
            if (valid)
                return Ok(new { status = "Chain Valid", blockCount = _todos.Count });

            return Conflict(new { status = "Chain Tampered", blockCount = _todos.Count });
        }
    }

    // ─────────────────────────────────────────────
    // GET /api/todos/{id}  →  200 OK | 404 Not Found
    // ─────────────────────────────────────────────
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(Todo), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult GetById(Guid id)
    {
        lock (_lock)
        {
            var todo = _todos.FirstOrDefault(t => t.Id == id);
            return todo is null ? NotFound() : Ok(todo);
        }
    }

    // ─────────────────────────────────────────────
    // POST /api/todos  →  201 Created | 400 Bad Request
    // Bonus Challenge B – SHA-256 hashing on every POST
    // ─────────────────────────────────────────────
    [HttpPost]
    [ProducesResponseType(typeof(Todo), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public IActionResult Create([FromBody] CreateTodoDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Title))
            return BadRequest(new { error = "Title must not be empty." });

        lock (_lock)
        {
            var previousHash = _todos.Count > 0 ? _todos[^1].Hash : "0";

            var todo = new Todo
            {
                Title    = dto.Title.Trim(),
                Completed = dto.Completed,
                PreviousHash = previousHash
            };

            // Compute the block's hash and seal it
            todo.Hash = BlockchainService.ComputeHash(todo);

            _todos.Add(todo);
            return CreatedAtAction(nameof(GetById), new { id = todo.Id }, todo);
        }
    }

    // ─────────────────────────────────────────────
    // PUT /api/todos/{id}  →  200 OK | 400 Bad Request | 404 Not Found
    // ─────────────────────────────────────────────
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(Todo), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult Update(Guid id, [FromBody] UpdateTodoDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Title))
            return BadRequest(new { error = "Title must not be empty." });

        lock (_lock)
        {
            var index = _todos.FindIndex(t => t.Id == id);
            if (index == -1) return NotFound();

            // Immutable update – replace node, recompute hash, preserve chain links
            var existing = _todos[index];
            var updated = new Todo
            {
                Id           = existing.Id,
                Title        = dto.Title.Trim(),
                Completed    = dto.Completed,
                CreatedAt    = existing.CreatedAt,
                PreviousHash = existing.PreviousHash
            };
            updated.Hash = BlockchainService.ComputeHash(updated);

            _todos[index] = updated;

            // Re-hash all subsequent blocks to keep chain valid after an update
            for (int i = index + 1; i < _todos.Count; i++)
            {
                var prev = _todos[i - 1];
                var current = _todos[i];
                var relinked = new Todo
                {
                    Id           = current.Id,
                    Title        = current.Title,
                    Completed    = current.Completed,
                    CreatedAt    = current.CreatedAt,
                    PreviousHash = prev.Hash
                };
                relinked.Hash = BlockchainService.ComputeHash(relinked);
                _todos[i] = relinked;
            }

            return Ok(_todos[index]);
        }
    }

    // ─────────────────────────────────────────────
    // DELETE /api/todos/{id}  →  204 No Content | 404 Not Found
    // ─────────────────────────────────────────────
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult Delete(Guid id)
    {
        lock (_lock)
        {
            var index = _todos.FindIndex(t => t.Id == id);
            if (index == -1) return NotFound();

            _todos.RemoveAt(index);

            // Re-link the chain after removal so hashes remain consistent
            for (int i = index; i < _todos.Count; i++)
            {
                var prevHash = i == 0 ? "0" : _todos[i - 1].Hash;
                var current  = _todos[i];
                var relinked = new Todo
                {
                    Id           = current.Id,
                    Title        = current.Title,
                    Completed    = current.Completed,
                    CreatedAt    = current.CreatedAt,
                    PreviousHash = prevHash
                };
                relinked.Hash = BlockchainService.ComputeHash(relinked);
                _todos[i] = relinked;
            }

            return NoContent();
        }
    }
}
