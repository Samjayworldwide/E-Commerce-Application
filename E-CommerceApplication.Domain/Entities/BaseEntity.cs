using System.Diagnostics.CodeAnalysis;

namespace E_CommerceApplication.Domain.Entities;

[SuppressMessage("ReSharper", "PropertyCanBeMadeInitOnly.Global")]
[SuppressMessage("ReSharper", "MemberCanBeProtected.Global")]
public class BaseEntity
{
    public DateTime CreatedOn { get; set; }

    public DateTime ModifiedOn { get; set; }
}