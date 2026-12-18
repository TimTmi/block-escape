# block-escape

1. **Bạn chọn game nào, và vì sao?**

   Mình chọn game "Block Out! Color Sort Puzzle" vì mình muốn thử thách bản thân bằng một game có vẻ khó để clone. Mình đã từng chơi hai tựa game còn lại và cảm thấy chúng tương đối dễ tiếp cận và tìm ra cách giải. Ngược lại, Block Out tạo cho mình ấn tượng về một bài toán gameplay phức tạp hơn, nên mình muốn chọn nó để phân tích.

2. **Bạn làm được gì, chưa làm được gì?**

   Làm được: kéo block theo cách di chuyển của game gốc (va chạm, rẽ vào khe đầu tiên, snap khi thả tay); exit có animation và tự snap vào cổng khi lệch dưới nửa ô; timer bắt đầu khi nhặt block đầu tiên, thắng/thua và restart; các cơ chế block không chữ nhật, tường bên trong, block nhiều lớp, khóa block và exit, shutter (sương mù). 5 level lưu dạng dữ liệu (`LevelAsset`), có main menu, màn chọn level và mở khóa level trong phiên chơi. Core logic viết bằng C# thuần, tách khỏi Unity, có 266 EditMode test. Level được kiểm tra tĩnh khi load (block nào cũng có exit cùng màu, các khóa đều mở được).

   Chưa làm được: consumable và booster; tool kiểm tra level giải được / số bước tối thiểu (mình thử BFS nhưng quá chậm với level 8 block, nên 5 level đều được giải thử bằng tay); custom Inspector để vẽ level; lưu tiến độ (mở khóa level bị reset mỗi lần mở game).

3. **Màn 5 khó hơn màn 1 ở chỗ nào? Bạn tăng độ khó bằng cách nào?**

   Màn 1 không có cơ chế đặc biệt nào hết, chỉ có 4 block thường trên bàn 5×6. Màn 5 phối hợp các cơ chế đã giới thiệu ở màn 2–4 (khóa exit, khóa block, block nhiều lớp) cùng cơ chế mới của riêng nó là shutter (ở đây dưới dạng sương mù che một góc bàn và nửa một exit).

   Mỗi màn tăng độ khó bằng cách giới thiệu thêm đúng 1 cơ chế mới. Ngoài ra: số block tăng (4 → 10) và không gian trống giảm (70% → 50% số ô); các khóa mở theo số ô đã thoát nên phải tính thứ tự gỡ block; thời gian giảm dần từ 130 s xuống 90 s.

4. **Nếu có thêm 1 tuần, bạn làm gì trước tiên?**

   Mình sẽ làm tool kiểm tra level trước: bộ giải có loại trạng thái trùng và cắt nhánh (A* với heuristic) để biết level có giải được không và cần ít nhất bao nhiêu bước. Hiện mình phải tự chơi thử từng level, nên mỗi lần sửa level là phải kiểm tra lại bằng tay. Sau đó là custom Inspector để vẽ level nhanh hơn, rồi tới booster và consumable.
