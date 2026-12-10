using System;

namespace CourseApi.Domain.Exceptions;

public class EntityAlreadyExistsExceptions:BaseException
{
      public EntityAlreadyExistsExceptions(string message, object? scope):base(message, scope){}
}
