using System;
using System.ComponentModel.DataAnnotations;

namespace VogueVaultSharedLibrary.Models
{
    public class User
    {
        public int UserId { get; set; }

        [Required, Display(Name = "Full Name")]
        public string FullName { get; set; } = string.Empty;

        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string PasswordHash { get; set; } = string.Empty;

        [Required]
        public string Role { get; set; } = "Customer"; 
        [Display(Name = "Phone Number")]
        public string PhoneNumber { get; set; } = string.Empty;


        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}