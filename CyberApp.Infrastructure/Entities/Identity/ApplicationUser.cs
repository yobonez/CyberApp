using CyberApp.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace CyberApp.Infrastructure.Entities.Identity
{
    public class ApplicationUser : IdentityUser
    {
        public ICollection<Article> Articles { get; set; } = new List<Article>();
        public ICollection<Comment> Comments { get; set; } = new List<Comment>();
    }
}
