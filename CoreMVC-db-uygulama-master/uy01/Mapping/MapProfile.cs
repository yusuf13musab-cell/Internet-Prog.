using AutoMapper;
using uy01.Models;
using uy01.ViewModels;

namespace uy01.Mapping
{
    public class MapProfile : Profile
    {
        public MapProfile()
        {
            CreateMap<Classroom, ClassroomModel>()
                .ForMember(dest => dest.StudentCount, opt => opt.MapFrom(src => src.Students != null ? src.Students.Count : 0))
                .ReverseMap();

            CreateMap<Lesson, LessonModel>().ReverseMap();
            CreateMap<Homework, HomeworkModel>().ReverseMap();
            CreateMap<Submission, SubmissionModel>()
                .ForMember(dest => dest.ClassroomName, opt => opt.MapFrom(src => src.Student != null && src.Student.Classroom != null ? src.Student.Classroom.Name : "-"))
                .ReverseMap();

            CreateMap<AppUser, UserModel>()
                .ForMember(dest => dest.ClassroomName, opt => opt.MapFrom(src => src.Classroom != null ? src.Classroom.Name : "Atanmadı"))
                .ReverseMap();
        }
    }
}
