namespace DirectorySnapshot.Core.Exceptions;

/// <summary>
/// Base exception class for all DirectorySnapshot.Core exceptions
/// </summary>
public class DirectorySnapshotException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DirectorySnapshotException"/> class.
    /// </summary>
    public DirectorySnapshotException()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="DirectorySnapshotException"/> class with a specified error message.
    /// </summary>
    /// <param name="message">The message that describes the error.</param>
    public DirectorySnapshotException(string message) : base(message)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="DirectorySnapshotException"/> class with a specified error message and a reference to the inner exception that is the cause of this exception.
    /// </summary>
    /// <param name="message">The error message that explains the reason for the exception.</param>
    /// <param name="innerException">The exception that is the cause of the current exception.</param>
    public DirectorySnapshotException(string message, Exception innerException) : base(message, innerException)
    {
    }
}

/// <summary>
/// Exception thrown when snapshot operations fail
/// </summary>
public class SnapshotOperationException : DirectorySnapshotException
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SnapshotOperationException"/> class.
    /// </summary>
    public SnapshotOperationException()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="SnapshotOperationException"/> class with a specified error message.
    /// </summary>
    /// <param name="message">The message that describes the error.</param>
    public SnapshotOperationException(string message) : base(message)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="SnapshotOperationException"/> class with a specified error message and a reference to the inner exception.
    /// </summary>
    /// <param name="message">The error message that explains the reason for the exception.</param>
    /// <param name="innerException">The exception that is the cause of the current exception.</param>
    public SnapshotOperationException(string message, Exception innerException) : base(message, innerException)
    {
    }
}

/// <summary>
/// Exception thrown when directory configuration operations fail
/// </summary>
public class DirectoryConfigurationException : DirectorySnapshotException
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DirectoryConfigurationException"/> class.
    /// </summary>
    public DirectoryConfigurationException()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="DirectoryConfigurationException"/> class with a specified error message.
    /// </summary>
    /// <param name="message">The message that describes the error.</param>
    public DirectoryConfigurationException(string message) : base(message)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="DirectoryConfigurationException"/> class with a specified error message and a reference to the inner exception.
    /// </summary>
    /// <param name="message">The error message that explains the reason for the exception.</param>
    /// <param name="innerException">The exception that is the cause of the current exception.</param>
    public DirectoryConfigurationException(string message, Exception innerException) : base(message, innerException)
    {
    }
}