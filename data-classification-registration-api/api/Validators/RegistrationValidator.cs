using FluentValidation;
using api.Models;
using System.Linq;

namespace api.Validators
{
    public class RegistrationValidator : AbstractValidator<DataRegistrationDtos>
    {
        public RegistrationValidator()
        {
            RuleFor(x => x.DepartMent)
                .NotEmpty().WithMessage("โปรดระบุ หน่วยงาน");

            RuleFor(x => x.LoginName)
                .NotEmpty().WithMessage("โปรดระบุ LoginName");

            RuleFor(x => x.DocumentName)
                .NotEmpty().WithMessage("โปรดระบุชื่อเอกสาร/ข้อมูล");

            RuleFor(x => x.DocumentType)
                .NotEmpty().WithMessage("โปรดระบุประเภทเอกสาร/ข้อมูล (Hard Copy, Electronic, Both)")
                .Must(x => new[] { "Hard Copy", "Electronic", "Both" }.Contains(x))
                .WithMessage("ประเภทเอกสาร/ข้อมูลต้องเป็น Hard Copy, Electronic หรือ Both");

            RuleFor(x => x.HasCopies)
                .NotEmpty().WithMessage("อนุญาตการทำสำเนาข้อมูลหรือไม่ (Yes, No)");

            RuleFor(x => x.DataDescription)
                .NotEmpty().WithMessage("โปรดระบุรายละเอียดของเอกสาร/ข้อมูล");

            RuleFor(x => x.Purpose)
                .NotEmpty().WithMessage("โปรดระบุวัตถุประสงค์ (ความจำเป็นในการจัดทำ/ใช้ข้อมูล)");

            RuleFor(x => x.ClassificationLevel)
                .NotEmpty().WithMessage("โปรดระบุการจัดชั้นของเอกสาร/ข้อมูล");

            RuleFor(x => x.ClassificationReason)
                .NotEmpty().WithMessage("โปรดระบุเหตุผลในการกำหนดชั้นความลับ");

            RuleFor(x => x.DataRole)
                .NotEmpty().WithMessage("โปรดระบุบทบาทและความรับผิดชอบ (Data Owner, Data User)");

            RuleFor(x => x.AcquisitionMethod)
                .NotEmpty().WithMessage("โปรดระบุที่มาของข้อมูล");

            RuleFor(x => x.IsDisclosedExternallyHardCopy)
                .NotEmpty().WithMessage("ข้อมูล Hard Copy มีการเปิดเผยภายนอกหรือไม่ (Y/N)");

            RuleFor(x => x.IsDisclosedExternallyElectronic)
                .NotEmpty().WithMessage("ข้อมูล Electronic มีการเปิดเผยภายนอกหรือไม่ (Y/N)");
        }
    }
}
