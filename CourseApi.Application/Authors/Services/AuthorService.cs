using CourseApi.Application.DTOs;
using CourseApi.Application.DTOs.AuthorDtos;
using CourseApi.Application.DTOs.CategoryDtos;
using CourseApi.Application.DTOs.CourseDtos;
using CourseApi.Application.HelpClasses;
using CourseApi.Application.Interfaces.Repositories;
using CourseApi.Application.Interfaces.Services;
using CourseApi.Domain.Entities;
using CourseApi.Domain.Exceptions;
using Microsoft.Extensions.Logging;

namespace CourseApi.Application.Authors.Services;

public class AuthorService : IAuthorService
{
      readonly ILogger<AuthorService> _logger;
      readonly IUnitOfWork _unitOfWork;
      readonly IAuthorRepository _authorRepository;
      readonly ICourseRepository _courseRepository;

      readonly ICategoryRepository _categoryRepository;

      public AuthorService(ILogger<AuthorService> logger, IUnitOfWork unitOfWork, IAuthorRepository authorRepository, ICourseRepository courseRepository, ICategoryRepository categoryRepository)
      {
            _logger = logger;
            _unitOfWork = unitOfWork;
            _authorRepository = authorRepository;
            _courseRepository = courseRepository;
            _categoryRepository = categoryRepository;
      }

      public async Task<GetAuthorDto> CreateAuthor(CreateAuthorDto authorDto, CancellationToken cancellationToken)
      {
            string authorName = authorDto.AuthorName;
            using (_logger.BeginScope(authorName))
            {
                  _logger.LogInformation("Creation of author started.");

                  Author? existedAuthor = (await _authorRepository.
                  GetAuthorsByNames(names: [authorDto.AuthorName], cancellationToken))
                  ?.FirstOrDefault();

                  if (existedAuthor is not null)
                  {
                        _logger.LogWarning("Creation of author failed.");
                        throw new EntityAlreadyExistsExceptions("Author entity with specified name already exists.", authorName);
                  }

                  Author createdAuthor = new Author() { Name = authorDto.AuthorName };
                  createdAuthor = _authorRepository.CreateAuthor(createdAuthor);
                  await _unitOfWork.SaveChangesAsync(cancellationToken);
                  _logger.LogInformation("Creation of author succeed.");
                  GetAuthorDto mappedAuthor = new GetAuthorDto()
                  {
                        AuthorId = createdAuthor.AuthorId,
                        Name = createdAuthor.Name
                  };
                  return mappedAuthor;
            }
      }

      public async Task<GetAuthorDto> GetAuthorById(int id, CancellationToken cancellationToken)
      {
            using (_logger.BeginScope(id))

            {
                  _logger.LogInformation("Getting of author started.");

                  Author? author = await _authorRepository.GetAuthorById(id, cancellationToken);

                  if (author is null)
                  {
                        _logger.LogWarning("Author retrieving failed.");
                        throw new EntityNotFoundException("Author hasn't been found", id);
                  }

                  GetAuthorDto mappedAuthor = new GetAuthorDto()
                  {
                        AuthorId = author.AuthorId,
                        Name = author.Name
                  };

                  if (author.Courses is not null)
                  {
                        mappedAuthor.Courses = author.Courses.Select(c => new GetCourseDto()
                        {
                              CourseId = c.CourseId,
                              CourseName = c.CourseName,
                              CourseRating = c.AverageRating,
                              CoursePrice = c.CourseDetails.CoursePrice
                        }).ToList();
                  }
                  _logger.LogInformation("Author retrieving succeed.");
                  return mappedAuthor;
            }
      }

      public async Task DeleteAuthor(int id, CancellationToken cancellationToken)
      {
            using (_logger.BeginScope(id))
            {
                  _logger.LogInformation("Author deleting started.");
                  Author? author = await _authorRepository.GetAuthorById(id, cancellationToken);
                  if (author is null)
                  {
                        _logger.LogWarning("Author deleting failed.");
                        throw new EntityNotFoundException($"Author with {id} ID hasn't been found", id);
                  }
                  _authorRepository.DeleteAuthor(author);
                  await _unitOfWork.SaveChangesAsync(cancellationToken);
                  _logger.LogInformation("Author deleting succeed.");
            }
      }

      public async Task<GetCourseByIdDto> AddCourseToAuthor(int authorId, CreateCourseDto courseDto, CancellationToken cancellationToken)
      {
            var scopeValues = new Dictionary<string, object>
            {
                  ["AuthorId"] = authorId,
                  ["CourseName"] = courseDto.Author
            };

            using (_logger.BeginScope(scopeValues))
            {
                  _logger.LogInformation("Course to author addition started.");
                  Author? requestedAuthor = await _authorRepository.GetAuthorById(authorId, cancellationToken);

                  if (requestedAuthor is null)
                  {
                        _logger.LogWarning("Course to author addition failed.");
                        throw new EntityNotFoundException("Requested author doesn't exist.", scopeValues);
                  }

                  Course? existingCourse = await _courseRepository.FindCourseByName(courseDto.CourseName, cancellationToken);

                  if (existingCourse is not null)
                  {
                        _logger.LogWarning("Course to author addition failed.");
                        throw new EntityAlreadyExistsExceptions($"Entity course with specified name: {existingCourse.CourseName} already exists.", scopeValues);
                  }

                  Course createdCourse = new Course()
                  {
                        CourseName = courseDto.CourseName,
                        CourseDetails = new CourseDetails()
                        {
                              CourseDescription = courseDto.CourseDescription,
                              CoursePrice = courseDto.CoursePrice
                        },
                        Author = requestedAuthor,
                  };

                  List<Category>? existedCategories = await _categoryRepository.GetCategoriesByNames(names: courseDto.Categories, cancellationToken);

                  createdCourse.Categories = await EntityDifferentiator.DifferentiateEntity(dtoNames: courseDto.Categories, existedValues: existedCategories);

                  _courseRepository.AddCourse(createdCourse);

                  await _unitOfWork.SaveChangesAsync(cancellationToken);
                  
                  _logger.LogInformation("Course to author addition succeed.");

                  GetCourseByIdDto mappedCourse = new GetCourseByIdDto()
                  {
                        CourseId = createdCourse.CourseId,
                        CourseName = createdCourse.CourseName,
                        CourseDescription = createdCourse.CourseDetails.CourseDescription,
                        CoursePrice = createdCourse.CourseDetails.CoursePrice,
                        Author = new GetAuthorDto()
                        {
                              AuthorId = createdCourse.AuthorId,
                              Name = createdCourse.Author.Name
                        },
                        Categories = createdCourse.Categories.Select(c => new GetCategoryDto() { CategoryName = c.Name }).ToList(),
                        CourseRating = createdCourse.AverageRating,
                        Reviews = createdCourse.Reviews is null ? null : createdCourse.Reviews.Select(r => new ReviewDto()
                        {
                              ReviewRating = r.ReviewRating,
                              ReviewText = r.ReviewText
                        }).ToList()
                  };

                  return mappedCourse;

            }


      }
}
