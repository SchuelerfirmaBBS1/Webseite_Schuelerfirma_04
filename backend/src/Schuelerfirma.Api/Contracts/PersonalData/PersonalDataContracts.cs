using System.ComponentModel.DataAnnotations;

namespace Schuelerfirma.Api.Contracts.PersonalData;

/// <summary>Body of <c>POST /api/admin/personal-data/erase</c>.</summary>
/// <param name="Email">E-mail address of the visitor whose data is erased (upper/lower case does not matter).</param>
public sealed record ErasePersonalDataRequest([Required, StringLength(320)] string Email);

/// <summary>What <c>POST /api/admin/personal-data/erase</c> deleted.</summary>
/// <param name="DeletedContactRequests">Deleted contact requests, including their mail state.</param>
public sealed record ErasePersonalDataResponse(int DeletedContactRequests);
