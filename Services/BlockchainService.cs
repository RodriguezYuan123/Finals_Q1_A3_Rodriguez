using System.Security.Cryptography;
using System.Text;
using TodoApi.Models;

namespace TodoApi.Services;

public static class BlockchainService
{
    /// <summary>
    /// Calculates a SHA-256 hash for a new Todo block using its content
    /// and the PreviousHash of the latest block in the chain.
    /// </summary>
    public static string ComputeHash(Todo todo)
    {
        var raw = $"{todo.Id}{todo.Title}{todo.Completed}{todo.CreatedAt:O}{todo.PreviousHash}";
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(raw));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    /// <summary>
    /// Traverses the entire list, re-calculates every hash, and returns
    /// true when the chain is intact.
    /// </summary>
    public static bool VerifyChain(IReadOnlyList<Todo> todos)
    {
        for (int i = 0; i < todos.Count; i++)
        {
            var expected = ComputeHash(todos[i]);
            if (todos[i].Hash != expected)
                return false;

            // Verify linkage — each block must point to its predecessor
            if (i > 0 && todos[i].PreviousHash != todos[i - 1].Hash)
                return false;
        }
        return true;
    }
}
