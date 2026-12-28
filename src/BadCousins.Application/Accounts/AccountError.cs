namespace BadCousins.Application.Accounts;

/// <summary>Field is the name of the request property or parameter the message is about.</summary>
public sealed record AccountError(string Field, string Message);
