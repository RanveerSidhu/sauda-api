using System;
using System.ComponentModel.DataAnnotations;

namespace GALerp_API.Models
{
    public class User : BaseEntity
    {
        [Key]
        public int UserId { get; set; }

        public string FullName { get; set; } = null!;
        public string Username { get; set; } = null!;
        public string PasswordHash { get; set; } = null!;

        public string Role { get; set; } = null!;   // Admin, Staff
        

     
    }
}
