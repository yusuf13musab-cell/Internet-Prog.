using AutoMapper;
using uy01.Models;
using uy01.ViewModels;

namespace uy01.Mapping
{
    public class MapProfile : Profile
    {
        public MapProfile()
        {
            CreateMap<Lesson, LessonModel>().ReverseMap();
            CreateMap<Homework, HomeworkModel>().ReverseMap();
            CreateMap<Submission, SubmissionModel>().ReverseMap();
            CreateMap<User, UserModel>().ReverseMap();
        }
    }
}
