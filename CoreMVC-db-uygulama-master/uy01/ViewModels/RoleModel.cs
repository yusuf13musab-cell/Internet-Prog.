using System.ComponentModel.DataAnnotations;

namespace uy01.ViewModels
{
    public class RoleModel
    {
        public string? Id { get; set; }

        [Display(Name = "Rol Adı")]
        [Required(ErrorMessage = "Rol adı giriniz!")]
        public string Name { get; set; } = "";

        [Display(Name = "Açıklama")]
        public string? Description { get; set; }

        public int UserCount { get; set; }
    }

    public class UserRoleAssignModel
    {
        public string UserId { get; set; } = "";
        public string FullName { get; set; } = "";
        public string UserName { get; set; } = "";
        public List<RoleCheckboxItem> Roles { get; set; } = new();
    }

    public class RoleCheckboxItem
    {
        public string RoleName { get; set; } = "";
        public string? Description { get; set; }
        public bool Selected { get; set; }
    }
}
