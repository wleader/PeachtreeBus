using System;

namespace PeachtreeBus.Exceptions;

/// <summary>
/// A base type for all exceptions thrown by the library.
/// </summary>
/// <param name="message"></param>
public abstract class PeachtreeBusException(string message, Exception? innerException = null) 
    : Exception(message, innerException);
