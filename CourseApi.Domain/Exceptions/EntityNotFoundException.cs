using System;

namespace CourseApi.Domain.Exceptions;

public class EntityNotFoundException:BaseException
{
       public EntityNotFoundException(string message, object? scope):base(message, scope){}
}
