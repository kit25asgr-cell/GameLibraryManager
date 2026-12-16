namespace GameLibrary.Exceptions;

/// <summary>
/// Base class for every exception the application throws on purpose.
/// The menu catches this one type and shows the message to the user,
/// so a mistake (bad input, unknown ID) never crashes the program.
/// </summary>
public class GameLibraryException : Exception
{
    public GameLibraryException(string message) : base(message) { }
    public GameLibraryException(string message, Exception innerException) : base(message, innerException) { }
}

/// <summary>Thrown when a value breaks a business rule (bad username, negative score, ...).</summary>
public class ValidationException : GameLibraryException
{
    public ValidationException(string message) : base(message) { }
}

/// <summary>Thrown when a username or title is already in use.</summary>
public class DuplicateEntityException : GameLibraryException
{
    public DuplicateEntityException(string message) : base(message) { }
}

/// <summary>Thrown when a player or game cannot be found.</summary>
public class EntityNotFoundException : GameLibraryException
{
    public EntityNotFoundException(string message) : base(message) { }
}

/// <summary>Thrown when a data file cannot be read or written.</summary>
public class DataFileException : GameLibraryException
{
    public DataFileException(string message) : base(message) { }
    public DataFileException(string message, Exception innerException) : base(message, innerException) { }
}

/// <summary>Thrown when another copy of the app is already using the data folder.</summary>
public class DataFolderLockedException : DataFileException
{
    public DataFolderLockedException(string message, Exception innerException) : base(message, innerException) { }
}

/// <summary>Thrown when the user leaves a prompt empty to cancel. The menu just says "Cancelled".</summary>
public class OperationCancelledByUserException : GameLibraryException
{
    public OperationCancelledByUserException() : base("Cancelled.") { }
}
