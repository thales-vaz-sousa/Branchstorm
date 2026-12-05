namespace BranchstormDomain.Security;

/// <summary>Sei quem é, mas isto não (403).</summary>
public class ForbiddenAccessException(string message = "Você não tem permissão para esta ação.") : Exception(message);

/// <summary>
/// O recurso não existe ou o usuário não pode vê-lo (404). Responder 404 em vez de 403
/// para não confirmar a existência de dados de outra equipe (IDOR).
/// </summary>
public class ResourceNotFoundException(string message = "Recurso não encontrado.") : Exception(message);

/// <summary>Não sei quem você é (401).</summary>
public class UnauthenticatedException(string message = "Token ausente, inválido ou expirado.") : Exception(message);
